/*
    Deja que sólo el sistema pueda cancelar los lotes contables (LPR) y las estimaciones directas (LED), igual que hacen
    InzLoteContable e InzLoteEstimacionDirecta. Un lote apuntado por un cierre contable sólo se cancela al eliminar el cierre
    (o con las opciones de anular lote / anular estimación), y esos trabajos buscan una única transición del sistema activa desde
    el estado del lote a la etapa de cancelado (TransitarALaEtapa): si no la hay, o hay más de una, el trabajo da error.

    Para cada estado de origen (Pendiente y Contabilizado de LPR y LED) hacia su estado cancelado oficial ('<sigla>: No contabilizado'):
      1. Elige la transición que queda: la que tiene el nombre del inicializador; si no la hay, una del sistema; si no, una de usuario.
      2. La deja activa, del sistema y con el nombre del inicializador (así al ejecutar el inicializador la encuentra y no crea otra).
      3. Desactiva las demás transiciones activas desde ese estado hacia cualquier estado cancelado de la misma sigla
         (no se borran, pueden estar en los hitos).

    Nombres del inicializador:
      LPR: Pendiente     -> 'LPR: Anular lote'        LPR: Contabilizado -> 'LPR: Descontabilizar'
      LED: Pendiente     -> 'LED: Tras desvincular'   LED: Contabilizado -> 'LED: Descontabilizar'

    Se puede volver a ejecutar. Con @Ejecutar = 0 solo muestra lo que haría. Las transiciones están en la caché de la aplicación:
    tras ejecutarlo hay que reciclar el grupo de aplicaciones del sitio (o publicar) para que se apliquen.
*/

set nocount on;
declare @Ejecutar bit = 0;

declare @Reglas table (ORIGEN varchar(250), DESTINO varchar(250), SIGLA varchar(10), NOMBRE varchar(250));
insert into @Reglas values
    ('LPR: Pendiente',     'LPR: No contabilizado', 'LPR', 'LPR: Anular lote'),
    ('LPR: Contabilizado', 'LPR: No contabilizado', 'LPR', 'LPR: Descontabilizar'),
    ('LED: Pendiente',     'LED: No contabilizado', 'LED', 'LED: Tras desvincular'),
    ('LED: Contabilizado', 'LED: No contabilizado', 'LED', 'LED: Descontabilizar');

declare @Cambios table (ID int, NOMBRE_ACTUAL varchar(250), ORIGEN varchar(250), DESTINO varchar(250), DEL_SISTEMA bit, ACTIVO bit,
                        NUEVO_NOMBRE varchar(250), NUEVO_DEL_SISTEMA bit, NUEVO_ACTIVO bit);

-- transición que queda por regla
with Candidatas as (
    select r.NOMBRE as NOMBRE_INZ, t.*, o.NOMBRE as N_ORIGEN, d.NOMBRE as N_DESTINO
         , row_number() over (partition by r.ORIGEN order by
               case when t.NOMBRE = r.NOMBRE then 0 when t.DEL_SISTEMA = 1 and t.ACTIVO = 1 then 1 when t.ACTIVO = 1 then 2 else 3 end, t.ID) as ORDEN
    from @Reglas r
    join SISDOC.CIRCUITO_DOC_ESTADO o on o.NOMBRE = r.ORIGEN
    join SISDOC.CIRCUITO_DOC_ESTADO d on d.NOMBRE = r.DESTINO
    join SISDOC.CIRCUITO_DOC_TRANSICION t on t.ID_ORIGEN = o.ID and t.ID_DESTINO = d.ID
)
insert into @Cambios
select ID, NOMBRE, N_ORIGEN, N_DESTINO, DEL_SISTEMA, ACTIVO, NOMBRE_INZ, 1, 1
from Candidatas where ORDEN = 1;

-- el resto de transiciones activas desde esos estados hacia un estado cancelado de la misma sigla
insert into @Cambios
select t.ID, t.NOMBRE, o.NOMBRE, d.NOMBRE, t.DEL_SISTEMA, t.ACTIVO, t.NOMBRE, t.DEL_SISTEMA, 0
from @Reglas r
join SISDOC.CIRCUITO_DOC_ESTADO o on o.NOMBRE = r.ORIGEN
join SISDOC.CIRCUITO_DOC_TRANSICION t on t.ID_ORIGEN = o.ID and t.ACTIVO = 1
join SISDOC.CIRCUITO_DOC_ESTADO d on d.ID = t.ID_DESTINO and d.CANCELADO = 1 and d.NOMBRE like r.SIGLA + ':%'
where not exists (select 1 from @Cambios c where c.ID = t.ID);

-- estados de origen sin ninguna transición a su cancelado oficial: hay que ejecutar el inicializador
select r.ORIGEN, r.DESTINO, 'Sin transición: ejecutar el inicializador' as AVISO
from @Reglas r
join SISDOC.CIRCUITO_DOC_ESTADO o on o.NOMBRE = r.ORIGEN
where not exists (select 1 from @Cambios c where c.ORIGEN = r.ORIGEN and c.NUEVO_ACTIVO = 1);

select ID, ORIGEN, DESTINO, NOMBRE_ACTUAL, DEL_SISTEMA, ACTIVO, NUEVO_NOMBRE, NUEVO_DEL_SISTEMA, NUEVO_ACTIVO
     , case when NOMBRE_ACTUAL = NUEVO_NOMBRE and DEL_SISTEMA = NUEVO_DEL_SISTEMA and ACTIVO = NUEVO_ACTIVO then 'Sin cambios' else 'Se modifica' end as RESULTADO
from @Cambios
order by ORIGEN, NUEVO_ACTIVO desc, ID;

if @Ejecutar = 0 return;

begin transaction;
begin try
    -- primero se desactivan las que sobran, para que el nuevo nombre no choque con el índice único (nombre, origen, destino)
    update t set ACTIVO = 0
    from SISDOC.CIRCUITO_DOC_TRANSICION t join @Cambios c on c.ID = t.ID
    where c.NUEVO_ACTIVO = 0 and t.ACTIVO = 1;

    update t set NOMBRE = c.NUEVO_NOMBRE, DEL_SISTEMA = 1, ACTIVO = 1
    from SISDOC.CIRCUITO_DOC_TRANSICION t join @Cambios c on c.ID = t.ID
    where c.NUEVO_ACTIVO = 1 and (t.NOMBRE <> c.NUEVO_NOMBRE or t.DEL_SISTEMA = 0 or t.ACTIVO = 0);

    commit transaction;
end try
begin catch
    rollback transaction;
    throw;
end catch;

select t.ID, o.NOMBRE as ORIGEN, d.NOMBRE as DESTINO, t.NOMBRE, t.DEL_SISTEMA, t.ACTIVO
from SISDOC.CIRCUITO_DOC_TRANSICION t
join SISDOC.CIRCUITO_DOC_ESTADO o on o.ID = t.ID_ORIGEN
join SISDOC.CIRCUITO_DOC_ESTADO d on d.ID = t.ID_DESTINO
where d.CANCELADO = 1 and (d.NOMBRE like 'LPR:%' or d.NOMBRE like 'LED:%')
order by o.NOMBRE, t.ACTIVO desc, t.ID;
