/*
    Elimina papeleras de archivos vacías (archivadores del tipo BAK, ver ExtensorDePapeleras) con todo lo que depende de ellas:
    - los vínculos con sus elementos (tablas <NEGOCIO>_ARCHIVADOR, columna ID_ELEMENTO2),
    - sus observaciones, permisos y trazas (SISDOC.ARCHIVADOR_OBSERVACION / _PERMISO / _TRAZA, columna ID_ELEMENTO),
    - y finalmente el archivador.

    Lo hace también el trabajo diario "Vaciar papeleras de archivos"; este script es para no esperar a que se ejecute.

    - @IdArchivador = null: todas las papeleras vacías de la BD; con un id, solo esa.
    - Solo toca archivadores del tipo BAK sin archivos ni carpetas. Si alguna otra tabla apunta al archivador con una columna que no es
      de vínculo (p. ej. TAREA.TAREA.ID_ARCHIVADOR), la papelera no se elimina y se indica en el resultado.
    - Las tablas que dependen del archivador se leen de las claves ajenas de la BD, así que sirve para cualquier BD.
    - Con @Ejecutar = 0 solo muestra lo que haría.
*/

-- Con QUOTED_IDENTIFIER OFF (lo que pone sqlcmd si no se le pasa -I) SQL Server no puede usar los índices únicos filtrados de
-- REGISTRO.REGISTRO y VENTA.FACTURA_EMT sobre sus ID_ARCHIVADOR_*, que necesita para comprobar sus claves ajenas, y el delete del
-- archivador falla con "Msg 8624 Internal Query Processor Error". SSMS y la aplicación ya lo tienen a ON.
set quoted_identifier on;
go

set nocount on;
declare @Ejecutar bit = 0;
declare @IdArchivador int = null;

-- tablas con clave ajena al archivador (salvo archivos y carpetas: con ellos la papelera no está vacía)
declare @Dependencias table (ESQUEMA sysname, TABLA sysname, COLUMNA sysname, DE_VINCULO bit);
insert into @Dependencias
select s.name, t.name, c.name
     , case when c.name in ('ID_ELEMENTO2', 'ID_ELEMENTO') then 1 else 0 end
from sys.foreign_keys fk
join sys.foreign_key_columns fkc on fkc.constraint_object_id = fk.object_id
join sys.tables t on t.object_id = fk.parent_object_id
join sys.schemas s on s.schema_id = t.schema_id
join sys.columns c on c.object_id = fkc.parent_object_id and c.column_id = fkc.parent_column_id
where fk.referenced_object_id = object_id('SISDOC.ARCHIVADOR')
  and not (s.name = 'SISDOC' and t.name in ('ARCHIVADOR_ARCHIVO', 'CARPETA'));

if object_id('tempdb..#Papeleras') is not null drop table #Papeleras;
create table #Papeleras (ID int primary key, NOMBRE varchar(250), VINCULOS varchar(max), BLOQUEADA_POR varchar(max));

insert into #Papeleras (ID, NOMBRE)
select a.ID, a.NOMBRE
from SISDOC.ARCHIVADOR a
join SISDOC.ARCHIVADOR_TIPO t on t.ID = a.ID_TIPO and t.SIGLA = 'BAK'
where (@IdArchivador is null or a.ID = @IdArchivador)
  and not exists (select 1 from SISDOC.ARCHIVADOR_ARCHIVO x where x.ID_ELEMENTO1 = a.ID)
  and not exists (select 1 from SISDOC.CARPETA c where c.ID_ARCHIVADOR = a.ID);

if @IdArchivador is not null and not exists (select 1 from #Papeleras)
    select @IdArchivador as ID_ARCHIVADOR, 'No es una papelera (tipo BAK) o no está vacía: no se elimina' as RESULTADO;

-- qué apunta a cada papelera: lo de vínculo se borra, lo demás la bloquea
declare @Esquema sysname, @Tabla sysname, @Columna sysname, @DeVinculo bit, @Sql nvarchar(max);

declare cDependencias cursor local fast_forward for select ESQUEMA, TABLA, COLUMNA, DE_VINCULO from @Dependencias;
open cDependencias;
fetch next from cDependencias into @Esquema, @Tabla, @Columna, @DeVinculo;
while @@fetch_status = 0
begin
    set @Sql = N'update p set ' + case when @DeVinculo = 1 then N'VINCULOS' else N'BLOQUEADA_POR' end + N' = isnull('
             + case when @DeVinculo = 1 then N'p.VINCULOS' else N'p.BLOQUEADA_POR' end + N' + '', '', '''') + @Nombre
               from #Papeleras p where exists (select 1 from ' + quotename(@Esquema) + N'.' + quotename(@Tabla) + N' d where d.' + quotename(@Columna) + N' = p.ID)';
    declare @Nombre varchar(500) = @Esquema + '.' + @Tabla;
    exec sp_executesql @Sql, N'@Nombre varchar(500)', @Nombre = @Nombre;
    fetch next from cDependencias into @Esquema, @Tabla, @Columna, @DeVinculo;
end
close cDependencias;
deallocate cDependencias;

select ID as ID_ARCHIVADOR, NOMBRE
     , case when BLOQUEADA_POR is not null then 'No se elimina: la referencia ' + BLOQUEADA_POR
            else 'Se elimina' + isnull(' con sus filas de ' + VINCULOS, '') end as RESULTADO
from #Papeleras
order by ID;

if @Ejecutar = 0 return;

begin transaction;
begin try
    declare cBorrar cursor local fast_forward for select ESQUEMA, TABLA, COLUMNA from @Dependencias where DE_VINCULO = 1;
    open cBorrar;
    fetch next from cBorrar into @Esquema, @Tabla, @Columna;
    while @@fetch_status = 0
    begin
        set @Sql = N'delete d from ' + quotename(@Esquema) + N'.' + quotename(@Tabla) + N' d
                     join #Papeleras p on p.ID = d.' + quotename(@Columna) + N' and p.BLOQUEADA_POR is null';
        exec sp_executesql @Sql;
        fetch next from cBorrar into @Esquema, @Tabla, @Columna;
    end
    close cBorrar;
    deallocate cBorrar;

    delete a
    from SISDOC.ARCHIVADOR a
    join #Papeleras p on p.ID = a.ID and p.BLOQUEADA_POR is null;

    select @@rowcount as PAPELERAS_ELIMINADAS;
    commit transaction;
end try
begin catch
    if @@trancount > 0 rollback transaction;
    throw;
end catch;
