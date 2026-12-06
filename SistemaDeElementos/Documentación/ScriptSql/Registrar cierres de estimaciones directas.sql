/*
    Registra como cierres contables (CONTABILIDAD.CIERRE_CONTABLE) los lotes de estimación directa (LED) ya generados de un autónomo,
    para verlos en la gestión de cierres contables igual que los de las sociedades.

    - Un cierre por lote, con la fecha de cierre igual al día en que se generó el lote: la estimación directa toma todas las facturas
      y pagos del ejercicio que aún no están en un lote, así que lo cerrado llega hasta ese día.
    - El nombre es el mismo que pone la aplicación: 'Cierre de <razón social> (<referencia del lote>)'.
    - Se registra también la auditoría de la inserción, como hace la aplicación.
    - No se registran los lotes cancelados ni los que ya tienen cierre (ID_LOTE es único en la tabla), así que se puede volver a ejecutar.

    Uso: ejecutar en la BD del cliente (p.e. la de Arkenos) indicando el NIF de la sociedad, las referencias de los lotes y el login con el
    que se registran. Con @Ejecutar = 0 solo muestra lo que haría.
*/

declare @Ejecutar bit = 0;
declare @NifDeLaSociedad varchar(25) = '<NIF de Arkenos>';
declare @Login varchar(50) = '<login del administrador>';

declare @Lotes table (REFERENCIA varchar(250) primary key);
insert into @Lotes (REFERENCIA) values
    ('2025-ARK-LED-20'),
    ('2026-ARK-LED-2'),
    ('2026-ARK-LED-3'),
    ('2026-ARK-LED-4');

------------------------------------------------------------------------------------------------------------------------------------
declare @IdSociedad int = (select ID from TERCEROS.SOCIEDAD where NIF = @NifDeLaSociedad);
declare @RazonSocial varchar(255) = (select RAZON_SOCIAL from TERCEROS.SOCIEDAD where ID = @IdSociedad);
declare @IdUsuario int = (select ID from ENTORNO.USUARIO where LOGIN = @Login);

if @IdSociedad is null begin raiserror('No existe la sociedad con NIF %s', 16, 1, @NifDeLaSociedad); return; end;
if @IdUsuario is null begin raiserror('No existe el usuario %s', 16, 1, @Login); return; end;

-- estados cancelados de los circuitos (parámetro de negocio CAD_Etapa_Cancelado)
declare @EstadosCancelados varchar(max) = (
    select p.VALOR
    from NEGOCIO.PARAMETRO p
    join NEGOCIO.NEGOCIO n on n.ID = p.ID_NEGOCIO
    where n.ENUMERADO = 'CircuitoDoc' and p.NOMBRE = 'CAD_Etapa_Cancelado');

declare @Cierres table (ID_LOTE int, REFERENCIA varchar(250), ESTADO varchar(250), CERRADA_EL datetime2(7), NOMBRE varchar(250), MOTIVO varchar(250));

insert into @Cierres (ID_LOTE, REFERENCIA, ESTADO, CERRADA_EL, NOMBRE, MOTIVO)
select c.ID
     , l.REFERENCIA
     , cast(c.ID_ESTADO as varchar(10))
     , cast(cast(c.FECCRE as date) as datetime2(7))
     , left('Cierre de ' + @RazonSocial + ' (' + c.REFERENCIA + ')', 250)
     , case
         when exists (select 1 from CONTABILIDAD.CIERRE_CONTABLE cc where cc.ID_LOTE = c.ID) then 'Ya tiene cierre'
         when exists (select 1 from string_split(isnull(@EstadosCancelados, ''), ',') e where ltrim(rtrim(e.value)) = cast(c.ID_ESTADO as varchar(10))) then 'Lote cancelado'
         else null
       end
from @Lotes l
left join SISDOC.CIRCUITO_DOC c on c.REFERENCIA = l.REFERENCIA;

-- lo que se va a hacer (MOTIVO informado = no se registra)
select REFERENCIA, ID_LOTE, ESTADO, CERRADA_EL, NOMBRE, isnull(MOTIVO, case when ID_LOTE is null then 'No existe el lote' else 'Se registra' end) as RESULTADO
from @Cierres
order by CERRADA_EL;

if @Ejecutar = 0 return;

begin transaction;
begin try
    declare @Insertados table (ID int, ID_LOTE int, CERRADA_EL datetime2(7), NOMBRE varchar(250));

    insert into CONTABILIDAD.CIERRE_CONTABLE (ID_SOCIEDAD, ID_LOTE, CERRADA_EL, NOMBRE, FECCRE, ID_CREADOR)
    output inserted.ID, inserted.ID_LOTE, inserted.CERRADA_EL, inserted.NOMBRE into @Insertados
    select @IdSociedad, ID_LOTE, CERRADA_EL, NOMBRE, sysdatetime(), @IdUsuario
    from @Cierres
    where ID_LOTE is not null and MOTIVO is null
    order by CERRADA_EL;

    insert into CONTABILIDAD.CIERRE_CONTABLE_AUDITORIA (ID_ELEMENTO, ID_USUARIO, OPERACION, REGISTRO, AUDITADO_EL)
    select i.ID, @IdUsuario, 'I'
         , (select i.ID as Id, @IdSociedad as IdSociedad, i.ID_LOTE as IdLote, i.CERRADA_EL as CerradaEl, i.NOMBRE as Nombre for json path, without_array_wrapper)
         , sysdatetime()
    from @Insertados i;

    commit transaction;

    select cc.* from CONTABILIDAD.CIERRE_CONTABLE cc where cc.ID_SOCIEDAD = @IdSociedad order by cc.CERRADA_EL;
end try
begin catch
    rollback transaction;
    throw;
end catch;
