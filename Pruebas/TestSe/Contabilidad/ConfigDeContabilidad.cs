namespace TestContabilidad
{
    // Datos de las pruebas de contabilidad: la sección "Contabilidad" de config.json
    public class ConfigDeContabilidad
    {
        // sociedad de la que se toman los preasientos; 0: la que tiene preasientos de más clases distintas
        public int IdSociedad { get; set; } = 0;

        // cuántos preasientos de cada clase (negocio referenciado: factura emitida, recibida, cobro, pago, almacén...) entran en la muestra
        public int PreasientosPorClase { get; set; } = 3;

        // carpeta donde se dejan los ficheros generados, en una subcarpeta con la fecha y hora de la ejecución; vacía: Resultados en la
        // carpeta del proyecto de pruebas (Pruebas/TestSe/Resultados) o, si no se encuentra, junto al ejecutable
        public string CarpetaDeResultados { get; set; } = "";
    }
}
