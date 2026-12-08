# Componente de Firma XAdES (FirmaDss)

Firma documentos XML con la librería europea DSS (Digital Signature Services) ejecutada desde C# como subproceso Java
(`Ayudas/Extensiones/FirmadorXadesService.cs`).

- **Facturae**: XAdES-EPES con la política de firma Facturae v3.1, la que exige FACe.
- **UBL**: XAdES-BASELINE-B dentro de `ext:UBLExtensions`.
- **Otros XML**: XAdES-BASELINE-B *enveloped*.

En Git sólo está el código fuente (`SistemaDeElementos/wwwroot/lib/jar/xades/src/Main.java`) y el script
`src/ImportarLibrerias64.bat`. El `FirmaDss.jar`, las librerías DSS (`lib/`) y el JRE portable (`wwwroot/lib/jre/`)
no están en Git ni viajan con los despliegues.

Cómo montarlo en un equipo, compilarlo, probarlo y llevarlo a los servidores: apartado 4 de
`SistemaDeElementos/Documentación/Manuales/Desarrollo/Instalación Se.md`.
