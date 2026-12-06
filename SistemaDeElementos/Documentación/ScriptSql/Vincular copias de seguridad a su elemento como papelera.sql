/*
    Las copias de seguridad (archivadores del tipo BAK) que se creaban al quitar un archivo de un elemento terminado se localizaban por su nombre
    ('<Negocio>: <referencia del elemento>'). Ahora ese archivador es la papelera del elemento y se localiza por estar vinculado a él como uno
    más de sus archivadores (ver ExtensorDePapeleras). Este script vincula las copias de seguridad existentes a su elemento y las renombra como
    las nuevas ('Papelera de <negocio>: <referencia>').

    - De momento sólo hay copias de seguridad de pagos (SE_INTERIORISMO y SE_TEST el 2026-12-05).
    - Las que no encuentran su elemento (se borró) se quedan como están: no son la papelera de nadie y el trabajo de vaciar papeleras no las toca.
    - Sus archivos no constan enviados a la papelera (no tienen la auditoría 'Papelera: ...'), así que el trabajo de vaciar papeleras no los
      elimina nunca; si se quieren eliminar, se hace a mano desde la papelera.
    - Se puede volver a ejecutar. Con @Ejecutar = 0 solo muestra lo que haría.
*/

set nocount on;
declare @Ejecutar bit = 0;

declare @Papeleras table (ID_ARCHIVADOR int, NOMBRE varchar(250), ID_PAGO int, REFERENCIA varchar(250), YA_VINCULADO bit);

insert into @Papeleras
select a.ID, a.NOMBRE, p.ID, p.REFERENCIA
     , case when exists (select 1 from GASTO.PAGO_ARCHIVADOR v where v.ID_ELEMENTO1 = p.ID and v.ID_ELEMENTO2 = a.ID) then 1 else 0 end
from SISDOC.ARCHIVADOR a
join SISDOC.ARCHIVADOR_TIPO t on t.ID = a.ID_TIPO and t.SIGLA = 'BAK'
left join GASTO.PAGO p on 'Pago: ' + p.REFERENCIA = a.NOMBRE
where a.NOMBRE like 'Pago: %';

select ID_ARCHIVADOR, NOMBRE, ID_PAGO, REFERENCIA
     , case when ID_PAGO is null then 'No existe el pago: se deja como está'
            when YA_VINCULADO = 1 then 'Ya vinculado'
            else 'Se vincula y se renombra a ''Papelera de pago: ' + REFERENCIA + '''' end as RESULTADO
from @Papeleras;

if @Ejecutar = 0 return;

begin transaction;
begin try
    insert into GASTO.PAGO_ARCHIVADOR (ID_ELEMENTO1, ID_ELEMENTO2)
    select ID_PAGO, ID_ARCHIVADOR from @Papeleras where ID_PAGO is not null and YA_VINCULADO = 0;

    update a set NOMBRE = 'Papelera de pago: ' + p.REFERENCIA
    from SISDOC.ARCHIVADOR a join @Papeleras p on p.ID_ARCHIVADOR = a.ID
    where p.ID_PAGO is not null;

    commit transaction;
end try
begin catch
    rollback transaction;
    throw;
end catch;
