# Facturador: pruebas y funcionamiento interno

Sacado del manual del API del facturador (no se muestra en la aplicación).

## 8. Herramienta de pruebas: TestFacturador

El proyecto `Pruebas/Facturador/TestFacturador` es una consola que permite probar la API sin escribir JSON a mano. Al arrancar pide la url base, el NIF de la sociedad emisora y el `apiKey` (se recuerdan para la siguiente vez) y muestra:

```
1. Crear cliente
2. Crear factura
3. Definición de las llamadas
0. Salir
```

- **1. Crear cliente**: pregunta uno a uno los campos de `epCrearCliente`, enseña la petición y pide confirmación antes de enviarla.
- **2. Crear factura**: pide el NIF del cliente, envía una factura de ejemplo a `epCrearFactura` y, si se crea, abre un submenú para descargar el XML/PDF, abrir la factura en Se10, rectificarla por datos erróneos o crear un cliente.
- **3. Definición de las llamadas**: **no llama al servidor**; muestra cómo debe montar un cliente externo cada petición (método, url completa con la url base y el NIF configurados, cabeceras y body) y el JSON que devuelve, es decir, el contenido del [apartado 4](#4-definición-de-las-llamadas) listo para copiar. El `apiKey` siempre se muestra como `XXXXXXXX`, de modo que la salida se puede enviar a un tercero sin exponer la clave. Submenú:

  ```
  1. Convenciones comunes (formato de respuesta y errores)
  2. Crear cliente            POST epCrearCliente
  3. Crear factura (directo)  POST epCrearFactura
  4. Crear factura (2 pasos)  GET epSolicitarFacturador + POST epCrearFacturaConGuid
  5. Solicitar PDF            GET epSolicitarPdf
  6. Solicitar XML            GET epSolicitarXml
  7. Descargar el fichero     GET epDescargaConGuid
  8. Rectificar por datos erróneos  POST epRectificarPorDe
  T. Todas
  0. Volver al menú principal
  ```

También hay ficheros `.http` de ejemplo en `SistemaDeElementos/PeticionesTest/`.

## 10. Anexo — Funcionamiento interno

*Información de referencia sobre el backend (`FacturadorController` / `Facturador`); no es necesaria para integrarse.*

1. **Autenticación**: el `apiKey` se valida contra el generado a partir de `IdSociedad + IdCg + IdTipoDeFactura`.
2. **Registro de la petición**: se crea una fila en `PeticionDeFacturaEmtDtm` con guid propio, fecha y tipo de operación (`enumOperacionFacturador`: `CrearFactura`, `AnularFactura`, `SolicitarPdf`, `SolicitarXml`, `RectificarPorDe`, `CrearCliente`), junto con `GuidDeConsultaPdf` y `GuidDeConsultaXml`. Se registra fuera de la transacción de creación para que, si algo falla, quede anotado el error.
3. **Creación de la prefactura** a partir del JSON.
4. **Transición a "Emitida"** (`FAE_Etapa_Emitida`).
5. **Envío a la AEAT (Verifactu)** si la sociedad lo usa y está activo; si no, se genera solo el PDF.
6. **Resultado**: `PeticionDeFacturaEmtDto` con `Mensaje` y `NumeroFactura`; el `estado` se decide según el texto de `Mensaje`.
7. **Errores**: si falla la emisión pero la prefactura ya existe, se confirma igualmente para conservar la trazabilidad.
8. **Usuario**: cada endpoint se ejecuta internamente como `Administrador`, con transacción y traza propias.
