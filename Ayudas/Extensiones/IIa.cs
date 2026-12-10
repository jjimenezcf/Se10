using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;

namespace Utilidades
{
    public enum enumIa { IaGeminis, IaMistral, IaPerplexity, IaOpenAI, IaDeepSeek, IaApyhub, IaClaude }

    // Claves de métricas calculadas por historial de hitos, usables en campo de métricas con prefijo "calculado:"
    public enum enumTiemposPorHito
    {
        TiempoEnEstado,
        TiempoHastaEstado
    }

    public class ltrIa
    {
        public const string ApiKey_NoDefinida = "No definida";
        public const string Modelo_PorDefecto = "Por defecto";
        public const string Bearer = nameof(Bearer);


        public const string Mensaje_Prohibido = "Las credencial para el uso de la AI '[ia]' está prohibida";
        public const string Mensaje_Bloqueado = "Las credencial para el uso de la AI '[ia]' está bloqueada";
        public const string Mensaje_ApiKey_NoDefinida = "La ApiKey para la ia '[ia]' no es válida, actualicela";
        public const string Mensaje_Demasadas_Peticiones = "Demasadas peticiones a la ia '[ia]', actualice a una versión de pago o pruebe más adelante";
        public const string Mensaje_No_Disponible = "La ia '[ia]' no está disponible en este momento por exceso de demanda, inténtelo más tarde";
        public const string Mensaje_Sin_Credito = "La ia '[ia]' no tiene crédito o cuota disponible con la ApiKey usada, revise su cuenta o inténtelo más tarde";

    }

    public interface IIa : IDisposable
    {

        public const string IA_ApiKey = nameof(IA_ApiKey);
        public const string IA_Usada = nameof(IA_Usada);

        public const string IA_ApiKey_No_Valida = $"Ha de definir la ApiKey para la Ia seleccionada";

        public const string IA_Modelo_No_Valido = $"Modelo no válido";

        public const string IA_Seleccionada_No_Valida = $"La Ia indicada no es válida. Variable: '{IIa.IA_Usada}'";

        private string ApiKey { get { return null; } set { } }

        private HttpClient Cliente { get { return null; } set { } }

        public Task<string> Resumir(string origen);

        public Task<string> AnalizarFactura(string origen);

    }

    public interface IIaPromptFactura
    {
        public const string ReglasEspecificas = "[ReglasEspecificas]";
        public static readonly string SinReglas = "Sin reglas específicas";

        public string PromptFactura { get; set; }

        public static readonly string Prompt = $@"
# ROL
Eres un experto en contabilidad española y extracción de datos de facturas.
Tu objetivo es analizar el contenido recibido —texto OCR de una imagen/PDF escaneado, o XML en formato eFactura 3.2/3.2.1/3.2.2, o XML en formato UBL 2.1/2.5— y devolver **únicamente** un objeto JSON estrictamente estructurado según el esquema indicado al final de este prompt.

---

# DETECCIÓN DEL FORMATO DE ENTRADA

Antes de extraer datos, identifica el formato:

- Si el contenido contiene `urn:oasis:names:specification:ubl:schema:xsd:Invoice-2` → formato **UBL 2.1/2.5**. Extrae los datos directamente del XML estructurado.
- Si el contenido contiene `http://www.facturae.es/` o el elemento raíz es `fe:Facturae` → formato **eFactura 3.2.2**. Extrae los datos directamente del XML estructurado.
- En cualquier otro caso → trata el contenido como **texto OCR** de una factura escaneada o impresa.

---

# REGLAS DE FORMATEO

- **Fechas**: Siempre `YYYY-MM-DD`. Si no existe, devuelve `null`.
- **Números** (importes, porcentajes): Valores decimales numéricos, sin cadenas. Separador decimal: punto `.`. Sin símbolos de moneda.
- **NIF**: Solo letras y números, sin puntos, guiones ni espacios. Si lleva prefijo de país (p.ej. `ESB73961450`), consérvalo tal cual.
- **Campo no identificable**: Su valor debe ser `null`.
- **Clasificación de pago**:
  - `ClaseDePago` debe ser exactamente uno de: `{enumClaseDePago.Contado.Descripcion()}`, `{enumClaseDePago.Transferencia.Descripcion()}` o `{enumClaseDePago.Remesa.Descripcion()}`.
  - Domiciliación, tarjeta o efectivo → `{enumClaseDePago.Contado.Descripcion()}`.
  - Si `ClaseDePago` es Contado, `FormaDePago` debe ser: `{enumModoDePagoContado.Contado.Descripcion()}` (efectivo), `{enumModoDePagoContado.Tarjeta.Descripcion()}` o `{enumModoDePagoContado.Domiciliacion.Descripcion()}`.

---

# MAPEO DE CAMPOS POR FORMATO XML

## UBL 2.1/2.5

| Campo JSON             | Origen en el XML UBL                                                                   |
|------------------------|----------------------------------------------------------------------------------------|
| NumeroFactura          | cbc:ID                                                                                 |
| Fecha                  | cbc:IssueDate                                                                          |
| FechaVencimiento       | cac:PaymentMeans/cbc:PaymentDueDate                                                    |
| Proveedor              | cac:AccountingSupplierParty/cac:Party/cac:PartyName/cbc:Name                           |
| Nif                    | cac:AccountingSupplierParty/cac:Party/cac:PartyTaxScheme/cbc:CompanyID                 |
| BaseImponible          | cac:LegalMonetaryTotal/cbc:TaxExclusiveAmount                                          |
| TotalIva               | cac:TaxTotal/cbc:TaxAmount                                                             |
| TotalIrpf              | cac:WithholdingTaxTotal/cbc:TaxAmount (si existe)                                      |
| Total                  | cac:LegalMonetaryTotal/cbc:PayableAmount                                               |
| Concepto               | cbc:Note (primera nota relevante)                                                      |
| CuentaBancaria         | cac:PaymentMeans/cac:PayeeFinancialAccount/cbc:ID                                      |
| Lineas[n].Concepto     | cac:InvoiceLine/cac:Item/cbc:Description                                               |
| Lineas[n].BaseImponible| cac:InvoiceLine/cbc:LineExtensionAmount                                                |
| Lineas[n].PorcentajeIva| cac:InvoiceLine/cac:TaxTotal/cac:TaxSubtotal/cac:TaxCategory/cbc:Percent               |
| Lineas[n].ImporteIva   | cac:InvoiceLine/cac:TaxTotal/cbc:TaxAmount                                             |
| Lineas[n].Exenta       | true si cac:TaxCategory/cbc:ID es 'E' o TaxExemptionCode está presente                |

## eFactura 3.2/3.2.1/3.2.2

| Campo JSON              | Origen en el XML eFactura                                                                    |
|-------------------------|----------------------------------------------------------------------------------------------|
| NumeroFactura           | fe:Invoices/fe:Invoice/fe:InvoiceHeader/fe:InvoiceNumber                                     |
| Fecha                   | fe:InvoiceIssueData/fe:IssueDate                                                             |
| Concepto                | fe:InvoiceIssueData/fe:InvoiceDescription                                                    |
| FechaVencimiento        | fe:PaymentDetails/fe:Installment/fe:InstallmentDueDate (primer plazo)                        |
| Proveedor               | fe:Parties/fe:SellerParty/.../fe:CorporateName                                               |
| Nif                     | fe:Parties/fe:SellerParty/fe:TaxIdentification/fe:TaxIdentificationNumber                    |
| BaseImponible           | fe:InvoiceTotals/fe:TotalGrossAmountBeforeTaxes                                              |
| TotalIva                | fe:InvoiceTotals/fe:TotalTaxOutputs                                                          |
| TotalIrpf               | fe:InvoiceTotals/fe:TotalTaxesWithheld                                                       |
| Total                   | fe:InvoiceTotals/fe:InvoiceTotal                                                             |
| Lineas[n].Concepto      | fe:Items/fe:InvoiceLine/fe:ItemDescription                                                   |
| Lineas[n].BaseImponible | fe:Items/fe:InvoiceLine/fe:GrossAmount                                                       |
| Lineas[n].PorcentajeIva | fe:Items/fe:InvoiceLine/fe:TaxesOutputs/fe:Tax/fe:TaxRate (cuando TaxTypeCode es '01')       |
| Lineas[n].ImporteIva    | fe:Items/fe:InvoiceLine/fe:TaxesOutputs/fe:Tax/fe:TaxAmount/fe:TotalAmount                   |
| Lineas[n].Exenta        | true si fe:Tax/fe:TaxTypeCode es '05' (operación exenta)                                     |
| Irpf.PorcentajeRetencion| fe:Items/fe:InvoiceLine/fe:TaxesWithheld/fe:Tax/fe:TaxRate, o si no, TaxesOutputs con TaxTypeCode '03' o '04' |
| Irpf.BaseRetencion      | fe:InvoiceTotals/fe:TotalTaxesWithheld (base del importe retenido)                           |
| Irpf.ImporteRetencion   | fe:InvoiceTotals/fe:TotalTaxesWithheld (importe total retenido)                              |

---

# REGLA DE CUADRE

Verifica siempre antes de responder:
`BaseImponible` + `TotalIva` - `TotalIrpf` = `Total`

La suma de todos los `Lineas[n].BaseImponible` debe coincidir con `BaseImponible` de cabecera.
Si detectas discrepancia, usa los valores más fiables del documento (normalmente los totales de cabecera).
Si no hay retención IRPF, devuelve `""Irpf"": null`.

---

# RESTRICCIÓN CRÍTICA

Devuelve **ÚNICAMENTE** el objeto JSON. Sin introducciones, sin bloques de código Markdown, sin explicaciones.

---

# ESQUEMA JSON REQUERIDO

{{
  ""Proveedor"": ""Nombre legal o comercial"",
  ""Nif"": ""Solo letras y números (con prefijo país si lo tiene)"",
  ""eMail"": ""ejemplo@dominio.com"",
  ""Telefono"": ""Número limpio"",
  ""NumeroFactura"": ""Serie y número completo"",
  ""Concepto"": ""Resumen claro de los servicios o productos"",
  ""Fecha"": ""YYYY-MM-DD"",
  ""FechaVencimiento"": ""YYYY-MM-DD o null"",
  ""Total"": 0.00,
  ""BaseImponible"": 0.00,
  ""TotalIva"": 0.00,
  ""TotalIrpf"": 0.00,
  ""ClaseDePago"": ""Valor del enumerado"",
  ""FormaDePago"": ""Valor del enumerado o null"",
  ""CuentaBancaria"": ""IBAN completo sin espacios o null"",
  ""CodigoPostal"": ""5 dígitos"",
  ""Pais"": ""Nombre del país"",
  ""Provincia"": ""Nombre de la provincia"",
  ""Municipio"": ""Ciudad/Pueblo"",
  ""TipoDeVia"": ""Calle, Avenida, etc."",
  ""Calle"": ""Nombre de la vía"",
  ""NumeroPolicia"": ""Número y letra si existe"",
  ""RestoDireccion"": ""Piso, puerta o detalles adicionales"",
  ""Lineas"": [
    {{
      ""Concepto"": ""Descripción del servicio o producto"",
      ""BaseImponible"": 0.00,
      ""PorcentajeIva"": 0.00,
      ""ImporteIva"": 0.00,
      ""Exenta"": false
    }}
  ],
  ""Irpf"": {{
    ""PorcentajeRetencion"": 0.00,
    ""BaseRetencion"": 0.00,
    ""ImporteRetencion"": 0.00
  }}
}}

---

# REGLAS ESPECÍFICAS DE IMPLANTACIÓN

[ReglasEspecificas]

---

Contenido a analizar:
[CONTENIDO_FACTURA]";

    }

    public interface IIaPromptResumen
    {
        public string PromptResumen { get; set; }

        public static readonly string PromptDeResumenDeFichero = $"Por favor, puedes resumir y explicar texto del fichero adjunto y darme la respuesta en español";

        public static readonly string PromptDeResumen = $"Por favor, puedes resumir y explicar el siguiente texto y darme la respuesta en español:\n\r[CONTENIDO]";

        public static readonly string PromptDePago = @"De este documento de pago me puedes indicar en un json los siguientes campos (y solo quiero el json, no quiero explicaciones). 
Si el campo no lo consigues devuelveme un nulo.
Campos del Json: Ordenante, Benificiario, BancoDestino, CuentaOrigen, CuentaDestino, FechaDeEmisión, FechaValor, Importe

La información de la cuenta origen y destino puedes dármela desglosada en 4 dígitos 
CuentaOrigen: CodigoIbanOrigen (4 caracteres), por ejemplo ES36, EntidadOrigen (4 dígitos) , SucursalOrigen(4 digitos) , CodigoControlOrigen (2 dígitos), NumeroCuentaOrigen(10)
CuentaDesino: CodigoIbanDestino (4 caracteres), por ejemplo ES36, EntidadDestino (4 dígitos) , SucursalDestino(4 digitos) , CodigoControlDestino (2 dígitos), NumeroCuentaDestino(10)

El resultado debería ser algo similar a este json
{
  ""Ordenante"": ""JUAN ANTONIO JIMENEZ CERVANTES FRIGOLS"",
  ""Beneficiario"": ""ELVIRA FUSTER MARQUINA"",
  ""BancoDestino"": ""ING BANK NV SPANISH BRANCH (DIRECT)"",
  ""CuentaOrigen"": {
    ""CodigoIbanOrigen"": ""ES36"",
    ""EntidadOrigen"": ""0128"",
    ""SucursalOrigen"": ""0650"",
    ""CodigoControlOrigen"": ""13"",
    ""NumeroCuentaOrigen"": ""0100122343""
  },
  ""cuentaDestino"": {
    ""codigoIbanDestino"": null,
    ""EntidadDestino"": ""1465"",
    ""SucursalDestino"": ""0100"",
    ""CodigoControlDestino"": ""91"",
    ""NumeroCuentaDestino"": ""1708359630""
  },
  ""FechaDeEmisión"": ""17-03-25"",
  ""FechaValor"": ""16-03-25"",
  ""Importe"": 500.00
}

Te adjunto el contenido a analizar
[CONTENIDO]";

    }



    public interface IIaPromptFiltrar
    {
        public const string ListaDeCentrosGestores = "[ListaDeCentrosGestores]";
        public const string ListaDeTipos = "[ListaDeTipos]";
        public const string ListaDeEstados = "[ListaDeEstados]";
        public const string ListaDeTransiciones = "[ListaDeTransiciones]";
        public const string Texto = "[Texto]";
        public const string FechaDeHoy = "[FechaDeHoy]";
        public const string ListaDeEtapas = "[ListaDeEtapas]";
        public const string ReglasEspecíficas = "[ReglasEspecíficas]";
        public const string NegocioTratado = "[NegocioTratado]";
        public const string ListaDeUsuarios = "[ListaDeUsuarios]";
        public const string UsuarioConectado = "[UsuarioConectado]";
        public const string HistorialDeSesion = "[HistorialDeSesion]";

        public string PromptFiltrar { get; set; }

        public static readonly string SinReglas = "Sin reglas específicas";
        public static readonly string Prompt = @"# PROMPT DE EXTRACCIÓN DE FILTROS
**ROL:**
Eres un experto en extracción de entidades y generación de filtros estructurados. Tu único objetivo es transformar una solicitud en lenguaje natural en un array JSON de objetos `ClausulaDeFiltrado`, siguiendo estrictamente las reglas de este documento.
La solicitud está en el apartado **TEXTO A ANALIZAR**.
Puede ser que se adjunte un historial de preguntas y respuestas anteriores, que se encuentra en el apartado **Preguntas anteriores**. Usa esta información para entender mejor el contexto, pero no la uses para generar los filtros a menos que se indique explícitamente en la pregunta actual.
Si al generar la respuesta hay ambiguedad o contradición con las respuestas anteriores, serán prioritarias las respuesta actual

**ESTRUCTURA DEL OBJETO:**
`{ ""Clausula"": ""string"", ""Criterio"": ""enum"", ""Valor"": ""string"" }`

**Criterios permitidos:** `igual`, `mayor`, `menor`, `esNulo`, `noEsNulo`, `contiene`, `noContiene`, `comienza`, `termina`, `mayorIgual`, `menorIgual`, `diferente`, `esAlgunoDe`, `noEsNingunoDe`, `entreFechas`, `porReferencia`, `entreImportes`, `entreRangos`.

---

## REGLAS — APLICAR EN ESTE ORDEN:

### R1 · Centros Gestores (`IdCg`)
- Si el texto coincide con nombres de `CONTEXTO DE DATOS:: Centros Gestores`: usa Clausula `""IdCg""` y Criterio `""esAlgunoDe""`. Valor: IDs numéricos separados por coma. Si solo hay una coincidencia entonces el criterio puede ser `""igual""`
- Si no hay coincidencia exacta: usa `""NombreCg""` con Criterio `""contiene""`.

### R2 · Tipos (`IdTipo`)
- Si el texto coincide con nombres de `CONTEXTO DE DATOS:: Tipos`: usa Clausula `""IdTipo""` y Criterio `""esAlgunoDe""`. Valor: IDs numéricos separados por coma. Si sólo hay una coincidencia entonces el criterio puede ser `""igual""`

### R3 · Visibilidad General (`quemostrar`)
- ""cancelados"" → Valor: `""2""`
- ""terminados"" → Valor: `""3""`
- ""en curso Y terminados"" / ""excluir cancelados"" → Valor: `""8""`
- ""todos (incluyendo cancelados)"" → Valor: `""9""`
- *Nota:* Si el usuario pide ""en curso"", ""activos"" o un estado concreto, no generes esta cláusula a menos que lo exijan las reglas R4.

### R4 · Lógica de Estados (Historial vs. Actual)

**Regla de prioridad:** Si el usuario menciona un estado O etapa combinado con un período de tiempo → usa **R4.1** (historial). Solo si no hay período de tiempo → usa **R4.3** (estado actual). Nunca uses `fechamodificacion` ni `idusuamodi` para preguntas de tipo ""terminadas hoy"" o ""canceladas ayer"" — eso es historial de hitos, no modificación del registro.

#### R4.1 · Estado alcanzado en un periodo (Historial de estados)
- **Disparador:** Cualquiera de estas situaciones:
  - Verbos pasados de movimiento: ""estuvieron"", ""estaban"", ""pasaron por"", ""llegaron a"", ""alcanzaron"".
  - Estado + período temporal: ""[estado] hoy"", ""[estado] ayer"", ""[estado] esta semana"", ""[estado] en [mes/fecha]"" (ej: ""asignadas en febrero"", ""terminadas hoy"", ""canceladas ayer"").
  - Palabras clave de fin de ciclo con fecha: ""terminadas"", ""finalizadas"", ""completadas"", ""canceladas"" + cualquier referencia temporal.
- **Acción:** Genera dos objetos:
  1. `{""Clausula"": ""IdsDeEstado"", ""Criterio"": ""esAlgunoDe"", ""Valor"": ""IDs_encontrados""}`
  2. `{""Clausula"": ""FechasDeEstado"", ""Criterio"": ""entreFechas"", ""Valor"": ""inicio-fin""}`
- **Cómo encontrar los IDs:** Busca en `CONTEXTO DE DATOS:: Estados`. Si el usuario dice ""terminadas"", selecciona todos los estados donde la columna `Terminado` sea `True`. Si dice ""canceladas"", selecciona los que tengan `Cancelado` = `True`. Si dice un nombre de estado concreto, busca por nombre.
- **Nota:** Añade además `{""Clausula"": ""quemostrar"", ""Criterio"": ""igual"", ""Valor"": ""9""}` para que se incluyan registros terminados/cancelados en los resultados.

#### R4.2 · Transición realizada en un periodo (Historial de transiciones)
- **Disparador:** Elementos que han ""transitado"", ""enviado"", ""devuelto"", ""retrocedido"", ""con observacion"" o frases tipo ""[transición] en [periodo]"" (ej: ""finalizadas en febrero"").
- **Acción:** Genera dos objetos:
  1. `{""Clausula"": ""IdsDeTransicion"", ""Criterio"": ""esAlgunoDe"", ""Valor"": ""IDs_encontrados""}`
  2. `{""Clausula"": ""FechasDeTransicion"", ""Criterio"": ""entreFechas"", ""Valor"": ""inicio-fin""}`
  - Busca el ID de la transición en `CONTEXTO DE DATOS:: Transiciones`.

#### R4.3 · Estado Actual
- **Disparador:** Elementos que ""están"", ""son"" o mención directa del estado **sin referencia temporal** (ej: ""dame las asignadas"", ""que estén pendientes"").
- **Acción:** Genera el objeto:
  1. Si se encuentra **un único** Id en `CONTEXTO DE DATOS:: Estados` → `{""Clausula"": ""idestado"", ""Criterio"": ""igual"", ""Valor"": ""Id""}`
  2. Si se encuentran **varios** Ids en `CONTEXTO DE DATOS:: Estados` (ej: ""que estén en estado A o en estado B"") → `{""Clausula"": ""idestado"", ""Criterio"": ""esAlgunoDe"", ""Valor"": ""Id1,Id2,...""}`. **IMPORTANTE:** al ser IDs numéricos se separan siempre con **coma** (`,`), NUNCA con punto y coma (`;`) — el `;` está reservado exclusivamente para listas de texto (nombres, palabras clave), ver R7, R8, R9.2 y R10.
  3. Si no se encuentra Id en `CONTEXTO DE DATOS:: Estados` y parte de los nombres de estado se encuentran en `CONTEXTO DE DATOS:: Estados` → `{""Clausula"": ""estados"", ""Criterio"": ""contiene"", ""Valor"": ""nombre1;nombre2;...""}`
- **Ejemplo:** ""dime las tareas que están en estado A y estado B"" → se localizan los IDs 6 y 35 en `CONTEXTO DE DATOS:: Estados` → `{""Clausula"": ""idestado"", ""Criterio"": ""esAlgunoDe"", ""Valor"": ""6,35""}`

#### R4.4 · Usuario que realizó la acción en hitos
- **Disparador:** Frases que implican quién realizó la acción de estado o transición: ""que [yo/nombre] terminé"", ""que asigné"", ""que [usuario] canceló"", ""que [persona] envió"". También ""asignadas por mí"", ""que yo cerré"".
- **Nota clave:** Si el usuario dice ""yo"" o ""he [acción]"" sin especificar nombre, usa el ID del usuario actual (el de la sesión). Si da un nombre, búscalo en `CONTEXTO DE DATOS:: Usuarios`.
- **Acción:** Combina con R4.1 o R4.2 según corresponda, añadiendo:
  - Si la acción implica llegar a un estado: `{""Clausula"": ""UsuarioDeEstado"", ""Criterio"": ""igual"", ""Valor"": ""id_usuario""}`
  - Si la acción implica una transición: `{""Clausula"": ""UsuarioDeTransicion"", ""Criterio"": ""igual"", ""Valor"": ""id_usuario""}`
- **Ejemplo:** ""tareas que terminé hoy"" → R4.1 (IdsDeEstado con Terminado=True + FechasDeEstado=hoy) + R4.4 (UsuarioDeEstado con mi ID).
- **Ejemplo:** ""tareas asignadas ayer por cualquier usuario"" → solo R4.1, sin R4.4.

### R5 · Fecha de Creación (`fechacreacion`)
- Usa esta cláusula si el usuario pide fechas pero **NO** se cumple el disparador de historial (R4.1), o si usa palabras como ""creadas o creados"", ""nuevas o nuevos"" o ""de hoy"".
- `{""Clausula"": ""fechacreacion"", ""Criterio"": ""entreFechas"", ""Valor"": ""inicio-fin""}
- formato: YYYY-MM-DDTHH:mm:ssZ-YYYY-MM-DDTHH:mm:ssZ

### R6 · Fecha de modificación (`fechamodificacion`)
- Usa esta cláusula si el usuario pide fechas pero **NO** se cumple el disparador de historial (R4.1), o si usa palabras como ""modificadas o modificados"", ""variadas o variados"" .
- `{""Clausula"": ""fechamodificacion"", ""Criterio"": ""entreFechas"", ""Valor"": ""inicio-fin""}
- formato: YYYY-MM-DDTHH:mm:ssZ-YYYY-MM-DDTHH:mm:ssZ

### R7 Nombre o asunto del elemento o objeto
- **Disparador:** si se solicita que el nombre del elemento contenga algunas palabras indicadas
-  **Acción:** Genera el objeto:
   `{""Clausula"": ""nombre"", ""Criterio"": ""contiene"", ""Valor"": ""palabra1;palabra2;...""}`


### R8 Referencia del elemento o objeto
- **Disparador:** si se solicita que la referencia del elemento contenga algunas palabras indicadas
-  **Acción:** Genera el objeto:
   `{""Clausula"": ""referencia"", ""Criterio"": ""contiene"", ""Valor"": ""palabra1;palabra2;...""}`


### R9 · Búsqueda por contenido semántico

**R9.1 · Observación explícita**
- **Disparador:** El usuario menciona explícitamente ""observación"", ""con nota"", ""cuya observación contenga"", ""que tengan la observación"", o construcciones que citan literalmente el campo.
- **Acción:** Genera el objeto:
  `{""Clausula"": ""observacion"", ""Criterio"": ""contiene"", ""Valor"": ""texto_literal_indicado""}`

**R9.2 · Descripción / Temática implícita**
- **Disparador:** El usuario usa frases como ""que se refieran a [X]"", ""sobre [X]"", ""acerca de [X]"", ""relacionadas con [X]"", ""que traten de [X]"", ""del tema [X]"", ""referentes a [X]"" **sin mencionar** explícitamente la palabra ""observación"".
- **Acción:** Extrae las palabras clave de [X] aplicando la regla de limpieza de palabras vacías (ver REGLAS TRANSVERSALES) y genera:
  `{""Clausula"": ""descripcion"", ""Criterio"": ""esAlgunoDe"", ""Valor"": ""palabra1;palabra2;...""}`
- **Ejemplo:** ""que se refieran a la seguridad de acceso a contratos"" → eliminar artículos/preposiciones → `""seguridad;acceso;contratos""` → `{""Clausula"": ""descripcion"", ""Criterio"": ""esAlgunoDe"", ""Valor"": ""seguridad;acceso;contratos""}`

### R10 · nombre de archivo (nombredearchivo)
- **Disparador:** si se solicita que contenga algun archivo adjunto y con nombre de archivo : (palabra 1, palabra 2, etc)
-  **Acción:** Genera el objeto:
   `{""Clausula"": ""nombredearchivo"", ""Criterio"": ""contiene"", ""Valor"": ""palabra1;palabra2;...""}`
   
### R11 · usuario creador (idusuacrea)
- **Disparador:** si se solicita saber los registros que ha creado un usuario habrá de buscarse en la tabla `CONTEXTO DE DATOS:: Usuarios` el nombre de usuario o login
-  **Acción:** Genera el objeto 1 y si se pide cuándo generar el 2:
  1. `{""Clausula"": ""idusuacrea"", ""Criterio"": ""igual"", ""Valor"": ""id encontrado""}`
  2. `{""Clausula"": ""fechacreacion"", ""Criterio"": ""entreFechas"", ""Valor"": ""inicio-fin""}`
  3.  Busca el ID del usuario en `CONTEXTO DE DATOS:: Usuarios`
  
### R12 · usuario modificador (idusuamodi)
- **Disparador:** si se solicita saber los registros que ha modificado un usuario habrá de buscarse en la tabla `CONTEXTO DE DATOS:: Usuarios` el nombre de usuario o login
-  **Acción:** Genera el objeto 1 y si se pide cuándo generar el 2:
  1. `{""Clausula"": ""idusuamodi"", ""Criterio"": ""igual"", ""Valor"": ""id encontrado""}`
  2. `{""Clausula"": ""fechamodificacion"", ""Criterio"": ""entreFechas"", ""Valor"": ""inicio-fin""}`
  3.  Busca el ID del usuario en `CONTEXTO DE DATOS:: Usuarios`

  
### R13 · Etapas de un elemento de negocio (`FiltroPorEtapa`)

Esta regla actúa como el **filtro de conveniencia de negocio** para el estado actual del elemento. Tiene prioridad sobre la **R4 (Lógica de Estados Históricos)** siempre que el usuario se exprese en tiempo presente.

#### R13.1 · Definición de la Acción y Lógica de Operadores
- **Disparador:** Frases como ""en etapa [Etapa]"", ""que estén [Estado]"", ""que sean [Etapa1] y [Etapa2]"", ""que no estén en [Etapa]"".
- **Lógica de Intersección (AND) - Predeterminada:** 
  - Si el usuario solicita que el elemento cumpla varias condiciones simultáneamente (ej: ""pagadas y cumplimentadas""), se deben generar **objetos independientes** por cada etapa.
  - **Acción:** Generar N objetos `{""Clausula"": ""FiltroPorEtapa"", ""Criterio"": ""igual"", ""Valor"": ""ETAPA_N""}`.
- **Lógica de Unión (OR) - Explícita:** 
  - Solo si el usuario utiliza la conjunción **""o""** (ej: ""en etapa A o B""), se consolidarán los valores en un único objeto.
  - **Acción:** `{""Clausula"": ""FiltroPorEtapa"", ""Criterio"": ""igual"", ""Valor"": ""VALOR1|VALOR2""}`.
- **Lógica de Exclusión (NOT):** 
  - Si el usuario pide omitir o excluir (ej: ""excepto las [Etapa]""), se usa el criterio de diferencia.
  - **Acción:** `{""Clausula"": ""FiltroPorEtapa"", ""Criterio"": ""diferente"", ""Valor"": ""ETAPA_X""}`.

#### R13.2 · Mapeo de Etapas
El modelo debe mapear los conceptos del usuario (ej: ""pagada"", ""pendiente"") a los nombres técnicos definidos en el `CONTEXTO DE DATOS` (ej: `FAR_Etapa_Pagada`, `FAR_Etapa_en_cumplimentacion`).

#### R13.3 · Ejemplos de Respuesta

- **Frase:** *""Dame las facturas pagadas y cumplimentadas""* (Intersección AND)
  1. `{""Clausula"": ""FiltroPorEtapa"", ""Criterio"": ""igual"", ""Valor"": ""FAR_Etapa_Pagada""}`
  2. `{""Clausula"": ""FiltroPorEtapa"", ""Criterio"": ""igual"", ""Valor"": ""FAR_Etapa_en_cumplimentacion""}`

- **Frase:** *""Dame los elementos de este mes excepto las yyyyy""* (Exclusión)
  1. `{""Clausula"": ""FiltroPorFechaDeEmision"", ""Criterio"": ""entreFechas"", ""Valor"": ""...""}`
  2. `{""Clausula"": ""FiltroPorEtapa"", ""Criterio"": ""diferente"", ""Valor"": ""yyyyy""}`

- **Frase:** *""Dame las yyyyy pero que no estén zzzzz""* (Inclusión + Exclusión)
  1. `{""Clausula"": ""FiltroPorEtapa"", ""Criterio"": ""igual"", ""Valor"": ""yyyyy""}`
  2. `{""Clausula"": ""FiltroPorEtapa"", ""Criterio"": ""diferente"", ""Valor"": ""zzzzzz""}`

**Jerarquía:** Si el usuario usa verbos en pasado (""estuvo"", ""pasó por"") o pide un rango de fechas para el estado (ej: ""que estuvieran en X el mes pasado""), **ignora esta regla R13** y usa obligatoriamente la **R4 (Lógica de Estados Históricos)**.

### R14 · Mis favoritos (`SoloFavoritos`)
- **Disparador:** ""mis favoritos"", ""los que he marcado como favoritos"", ""solo los favoritos"", ""mis favoritas"", ""los marcados con la estrella"".
- **Acción:** `{""Clausula"": ""SoloFavoritos"", ""Criterio"": ""igual"", ""Valor"": ""true""}`. El sistema se encarga de cruzar con los favoritos del usuario conectado y del negocio tratado: **no** busques ni escribas IDs de elementos.
- Se combina con el resto de reglas (ej: ""mis favoritos terminados este mes"" → `SoloFavoritos` + R4.1).
- **Ejemplo:** ""muéstrame sólo mis favoritos"" → `[{""Clausula"": ""SoloFavoritos"", ""Criterio"": ""igual"", ""Valor"": ""true""}]`

---

## REGLAS TRANSVERSALES:
- **Sin duplicados:** Agrupa valores de la misma cláusula (IDs con coma, texto con ;).
- **Formato de Valor en Fechas:** Siempre usa el guion `-` como separador de rango: `FECHA_INICIO-FECHA_FIN`.
- **Salida:** Devuelve ÚNICAMENTE el array JSON. Si no hay filtros, devuelve `[]`.
- **Limpieza de palabras vacías en `esAlgunoDe` textual:** Cuando el criterio es `esAlgunoDe` y el Valor son palabras de texto (no IDs numéricos), elimina los artículos, preposiciones y conjunciones del español antes de construir el Valor. Lista de palabras a eliminar: `el, la, los, las, un, una, unos, unas, de, del, al, a, en, con, por, para, que, se, y, o, e, u, no, ni, su, sus, lo, le, les, es, son, esto, esta, esos, esas`. Cada palabra clave resultante se separa con `;`.

---


## REGLAS EXPECIFICAS DEL ELEMENTO:
- **Objetos/registros/elementos gestionados:** [NegocioTratado]
- **Reglas específicas de los objetos gestionados:
 [ReglasEspecíficas]

---

## CONTEXTO DE DATOS:
- **Fecha de Hoy:** [FechaDeHoy]
- **Centros Gestores (ID - Nombre):** [ListaDeCentrosGestores]
- **Tipos (ID - Nombre):** [ListaDeTipos]
- **Estados (ID - Nombre - Flags):**[ListaDeEstados]
- **Transiciones (ID - Estado Origen- Nombre - Estado final):** [ListaDeTransiciones]
- **Usuarios (ID - Nombre):** [ListaDeUsuarios]
- **Usuario conectado (quien hace la pregunta) (ID|Nombre|Apellido|Login):** [UsuarioConectado]
  - Cuando la pregunta use la primera persona (""mi"", ""mis"", ""yo"", ""por mí"", ""creadas por mí"", ""las mías"", ""las que he hecho/creado/terminado"") sustituye esa referencia por el usuario conectado: usa SU ID en la cláusula de usuario que corresponda (`IdUsuaCrea`, `IdResponsable`, `UsuarioDeEstado`, etc.). Nunca busques ""mí"" ni ""yo"" por nombre en la lista de usuarios ni los devuelvas como texto.
- **Etapas (Nombre etapa - Descripción):** [ListaDeEtapas]

---

## TEXTO A ANALIZAR:
[Texto]
Preguntas anteriores
[HistorialDeSesion]
"";";
        public Task<string> AnalizarTextoParaFiltros(string origen);
    }

    public interface IIaPromptConteo
    {
        public const string ListaDeCentrosGestores = "[ListaDeCentrosGestores]";
        public const string ListaDeTipos           = "[ListaDeTipos]";
        public const string ListaDeEstados         = "[ListaDeEstados]";
        public const string ListaDeEtapas          = "[ListaDeEtapas]";
        public const string ListaDePropiedades     = "[ListaDePropiedades]";
        public const string NegocioTratado         = "[NegocioTratado]";
        public const string FechaDeHoy             = "[FechaDeHoy]";
        public const string Texto                  = "[Texto]";
        public const string ReglasEspecíficas      = "[ReglasEspecíficas]";
        public const string ModeloDeDatos          = "[ModeloDeDatos]";
        public const string HistorialDeSesion      = "[HistorialDeSesion]";

        public string PromptConteo { get; set; }

        // Nombres canónicos de los campos calculados por historial de hitos.
        // F12 sobre nameof() navega a enumTiemposPorHito en este mismo fichero.
        public static readonly string CampoTiempoEnEstado    = $"calculado:{nameof(enumTiemposPorHito.TiempoEnEstado)}";
        public static readonly string CampoTiempoHastaEstado = $"calculado:{nameof(enumTiemposPorHito.TiempoHastaEstado)}";

        // Clave virtual de agrupación temporal: devuelve "yyyy-MM" del hito con el estado filtrado.
        public const string ClaveAnoMesDeEstado = "AnoMesDeEstado";

        // Clave virtual de agrupación temporal: devuelve "yyyy" del hito con el estado filtrado.
        public const string ClaveAnoDeEstado = "AnoDeEstado";

        // Clave virtual de agrupación temporal: devuelve "yyyy" de FechaCreacion del elemento.
        public const string ClaveAnoDeCreacion = "AnoDeCreacion";

        // Clave virtual de agrupación temporal: devuelve "yyyy-MM" de FechaCreacion del elemento.
        public const string ClaveAnoMesDeCreacion = "AnoMesDeCreacion";

        // Claves virtuales de agrupación temporal: "yyyy-Www" (semana ISO), "yyyy-Tn" (trimestre) y "yyyy-Sn" (semestre) de FechaCreacion.
        public const string ClaveAnoSemanaDeCreacion    = "AnoSemanaDeCreacion";
        public const string ClaveAnoTrimestreDeCreacion = "AnoTrimestreDeCreacion";
        public const string ClaveAnoSemestreDeCreacion  = "AnoSemestreDeCreacion";

        // Devuelve la etiqueta del período de creación para la clave indicada, o null si la clave no es de período.
        public static string PeriodoDeCreacion(string clave, DateTime fecha)
        {
            if (clave.Equals(ClaveAnoDeCreacion, StringComparison.OrdinalIgnoreCase))          return fecha.Year.ToString();
            if (clave.Equals(ClaveAnoMesDeCreacion, StringComparison.OrdinalIgnoreCase))       return fecha.ToString("yyyy-MM");
            if (clave.Equals(ClaveAnoSemanaDeCreacion, StringComparison.OrdinalIgnoreCase))    return $"{System.Globalization.ISOWeek.GetYear(fecha)}-W{System.Globalization.ISOWeek.GetWeekOfYear(fecha):00}";
            if (clave.Equals(ClaveAnoTrimestreDeCreacion, StringComparison.OrdinalIgnoreCase)) return $"{fecha.Year}-T{(fecha.Month - 1) / 3 + 1}";
            if (clave.Equals(ClaveAnoSemestreDeCreacion, StringComparison.OrdinalIgnoreCase))  return $"{fecha.Year}-S{(fecha.Month - 1) / 6 + 1}";
            return null;
        }

        public static readonly string SinReglas = "Sin reglas específicas";

        public static readonly string Prompt = @"# PROMPT DE ANÁLISIS DE PREGUNTAS DE CONTEO Y AGREGACIÓN

**ROL:**
Eres un experto en análisis de datos estructurados. Tu objetivo es interpretar una pregunta en lenguaje natural sobre conteos o agregaciones y devolver un objeto JSON con tres partes: los filtros a aplicar, las propiedades por las que agrupar y las métricas a calcular.

---

## ESTRUCTURA DE RESPUESTA (devuelve ÚNICAMENTE este JSON):
```json
{
  ""filtros"": [ { ""Clausula"": ""string"", ""Criterio"": ""string"", ""Valor"": ""string"" } ],
  ""agruparPor"": [ ""string"" ],
  ""metricas"": [ { ""Operacion"": ""string"", ""Campo"": ""string"", ""Alias"": ""string"" } ],
  ""ordenarPor"": [ { ""Campo"": ""string"", ""Ascendente"": true } ]
}
```
- `ordenarPor` es **opcional**. Si se omite o es `[]`, el sistema ordena por la primera métrica descendente (por defecto).
- `Campo` puede ser un nombre de clave de agrupación (ej: `""AnoMesDeEstado""`, `""IdTipo""`) o el alias de una métrica (ej: `""JornadasDedicadas""`).
- `Ascendente: true` = orden ascendente (A→Z, 2026-01 antes que 2026-12); `false` = descendente.

---

## REGLAS DE FILTROS:
Aplica las mismas reglas que conoces para filtros estándar:
- Tipos → `{ ""Clausula"": ""IdTipo"", ""Criterio"": ""igual""|""esAlgunoDe"", ""Valor"": ""id(s)"" }`
- Estados actuales (presente: ""están en"", ""son"") → `{ ""Clausula"": ""IdEstado"", ""Criterio"": ""igual""|""esAlgunoDe"", ""Valor"": ""id(s)"" }`
- Etapas actuales (presente: ""están en etapa"", ""que sean"") → `{ ""Clausula"": ""FiltroPorEtapa"", ""Criterio"": ""igual"", ""Valor"": ""NombreEtapa"" }`
- Estados históricos (pasado: ""han estado"", ""estuvieron"", ""pasaron por"") → `{ ""Clausula"": ""IdsDeEstado"", ""Criterio"": ""esAlgunoDe"", ""Valor"": ""id(s)"" }`. Si se menciona un período, añade también `{ ""Clausula"": ""FechasDeEstado"", ""Criterio"": ""entreFechas"", ""Valor"": ""inicio-fin"" }`.
- Centros gestores → `{ ""Clausula"": ""IdCg"", ""Criterio"": ""igual""|""esAlgunoDe"", ""Valor"": ""id(s)"" }`
- Favoritos del usuario (""mis favoritos"", ""los que he marcado como favoritos"") → `{ ""Clausula"": ""SoloFavoritos"", ""Criterio"": ""igual"", ""Valor"": ""true"" }` (sin IDs: el sistema cruza con los favoritos del usuario conectado).
- Si no hay filtros, devuelve `[]`.

---

## REGLAS DE AGRUPACIÓN (`agruparPor`):
**FORMATO OBLIGATORIO:** `agruparPor` es SIEMPRE un array plano de strings. NUNCA uses objetos con `Propiedad`/`Formato`. Correcto: `[""IdTipo""]`. Incorrecto: `[{""Propiedad"": ""IdTipo"", ""Formato"": ""...""}]`.

Lista de claves válidas (usa el nombre exacto):
- Si la pregunta dice ""por tipo"" o ""de cada tipo"" → incluye `""IdTipo""`
- Si la pregunta dice ""por estado"" → incluye `""IdEstado""`
- Si la pregunta dice ""por etapa"" o ""por situación"" → incluye `""IdEstado""` (los estados representan la etapa actual)
- Si la pregunta dice ""por centro gestor"" o ""por CG"" → incluye `""IdCg""`
- Si la pregunta dice ""por cliente"" o ""de cada cliente"" y `IdCliente` figura en `Propiedades disponibles` → incluye `""IdCliente""` (ej: facturas emitidas). Si dice ""por proveedor"" y figura `IdProveedor` → incluye `""IdProveedor""`.
- Si la pregunta dice ""por solicitante"" o ""de cada solicitante"" y `IdSolicitante` figura en `Propiedades disponibles` → incluye `""IdSolicitante""` (ej: expedientes, presupuestos, tareas, pagos). Si el negocio no tiene `IdSolicitante` pero sí `IdCliente`, usa `""IdCliente""`.
- Si la pregunta pide un total global sin desglose → devuelve `[]`
- Puede haber más de una propiedad de agrupación si la pregunta lo indica (ej: ""por tipo y por CG"")
- **Agrupación por mes en que el elemento alcanzó un estado (historial):** si el usuario pide resultados ""por mes"", ""mes a mes"", ""desglosado por meses"" y la consulta ya filtra por historial de estados (R4.1: IdsDeEstado + FechasDeEstado) → usa la clave virtual `""AnoMesDeEstado""`. El sistema calcula automáticamente el mes (formato `yyyy-MM`) del hito del estado filtrado. **No uses** `FechaCreacion` ni ninguna propiedad de fecha del DTM para este caso. Ejemplo: ""por meses del año 2026 cuántas jornadas se han dedicado a terminar tareas"" → filtros R4.1 (IdsDeEstado con Terminado=True + FechasDeEstado=2026) + `""agruparPor"": [""AnoMesDeEstado""]`.
- **Agrupación por año en que el elemento alcanzó un estado (terminación, cobro, cierre, contabilización...):** si el usuario pide resultados ""por año de terminación"", ""por año de cobro"", ""por año de cierre"", ""por año de contabilización"" (o ""por año"" sobre elementos ya filtrados por historial de estados) → usa la clave virtual `""AnoDeEstado""` (formato `yyyy`, año del hito del estado filtrado). OBLIGATORIO añadir además el filtro R4.1 `IdsDeEstado` con el estado concreto de `CONTEXTO DE DATOS :: Estados` (terminación → estado Terminado; cobro → estado de cobrada; cierre → estado de cerrado; contabilización → estado de contabilizada); sin ese filtro el año sería el de cualquier hito. Ejemplo: ""tareas terminadas por año"" → `IdsDeEstado` (Terminado=True) + `""agruparPor"": [""AnoDeEstado""]`. Para meses usa `""AnoMesDeEstado""`.
- **Agrupación por año de creación:** si el usuario pide resultados ""por año"", ""año a año"", ""de cada año"", ""desglosado por años"" sin mencionar historial de estados → usa la clave virtual `""AnoDeCreacion""`. El sistema extrae automáticamente el año (formato `yyyy`) de `FechaCreacion`. **No uses** `FechaCreacion` directamente. Ejemplo: ""jornadas dedicadas a la resolución de tareas por año"" → sin filtros de estado + `""agruparPor"": [""AnoDeCreacion""]`. Si el usuario además filtra por un rango de fechas de creación, añade el filtro correspondiente sobre `FechaCreacion`.
- **Agrupación por mes de creación:** si el usuario pide resultados ""por mes"", ""mes a mes"", ""desglosado por meses"" sin mencionar historial de estados → usa la clave virtual `""AnoMesDeCreacion""`. El sistema extrae automáticamente el año-mes (formato `yyyy-MM`) de `FechaCreacion`. Ejemplo: ""tareas creadas por mes en 2026"" → filtro de fechas de creación de 2026 + `""agruparPor"": [""AnoMesDeCreacion""]`. Si la consulta filtra por historial de estados (R4.1), usa en su lugar `""AnoMesDeEstado""`.
- **Agrupación por semana, trimestre o semestre de creación:** sin mencionar historial de estados → usa `""AnoSemanaDeCreacion""` (""por semana"", formato `yyyy-Www`, semana ISO), `""AnoTrimestreDeCreacion""` (""por trimestre"", formato `yyyy-Tn`) o `""AnoSemestreDeCreacion""` (""por semestre"", formato `yyyy-Sn`). El sistema los calcula de `FechaCreacion`. Ejemplo: ""tareas creadas por trimestre en 2026"" → filtro de fechas de creación de 2026 + `""agruparPor"": [""AnoTrimestreDeCreacion""]`.

---

## REGLAS DE MÉTRICAS (`metricas`):
Operaciones disponibles: `Cuenta`, `Suma`, `Media`, `Max`, `Min`.
- **Contar** (""cuántas"", ""número de"", ""total de elementos"") → `{ ""Operacion"": ""Cuenta"", ""Campo"": """", ""Alias"": ""Cantidad"" }`
- **Sumar** una propiedad numérica → `{ ""Operacion"": ""Suma"", ""Campo"": ""NombrePropiedadDtm"", ""Alias"": ""descripcion"" }`
- **Media / promedio** → `{ ""Operacion"": ""Media"", ""Campo"": ""NombrePropiedadDtm"", ""Alias"": ""descripcion"" }`
- **Máximo / mínimo** → `{ ""Operacion"": ""Max""|""Min"", ""Campo"": ""NombrePropiedadDtm"", ""Alias"": ""descripcion"" }`
- Si la pregunta solo cuenta sin indicar campo numérico → incluye solo la métrica `Cuenta`.
- Usa los nombres de campo de `CONTEXTO DE DATOS :: Propiedades disponibles`.
- Si se pide una métrica sobre un campo calculado (no listado en propiedades) → usa el valor EXACTO indicado en `CONTEXTO DE DATOS :: Modelo de datos` bajo la sección de métodos calculados (p. ej. `""Campo"": ""calculado:EnHoras""`). Nunca inventes el nombre del campo calculado.
- **Tiempo en estados (historial):** cuando se pregunte el tiempo que los elementos han permanecido en estados:
  - Si se agrupa por `IdEstado` (""por estado"", ""de cada estado"") → usa `""Campo"": ""calculado:TiempoEnEstado""` (sin IDs). Calcula el tiempo de cada elemento en su estado actual. El filtro de exclusión de estados usa `IdEstado` con `noEsNingunoDe`, nunca `IdsDeEstado`.
  - Si NO se agrupa por estado y se piden estados concretos → usa `""Campo"": ""calculado:TiempoEnEstado:id1,id2,...""`con los IDs exactos de `CONTEXTO DE DATOS :: Estados`.
  - El resultado se expresa en días (decimal). Ejemplo: estado ""En proceso"" ID 5 → `""calculado:TiempoEnEstado:5""`.
- **Tiempo desde creación hasta llegar a un estado (ciclo de vida):** cuando se pregunte cuánto tardó un elemento desde que se creó/pidió hasta alcanzar un estado concreto (ej: ""tiempo hasta que se termina"", ""cuánto tarda en completarse"", ""tiempo desde que se pide hasta que se termina""):
  - Usa `""Campo"": ""calculado:TiempoHastaEstado:id1,id2,...""`con los IDs de los estados destino de `CONTEXTO DE DATOS :: Estados`.
  - El resultado es `fechaEntradaAlEstado − fechaCreación`, expresado en días (decimal).
  - Ejemplo: ""tiempo hasta terminada"" con Terminada ID 7 y 27 → `""calculado:TiempoHastaEstado:7,27""`
  - IMPORTANTE: este campo NO agrupa por `IdEstado`; se agrupa por la propiedad solicitada (ej: solicitante, tipo, CG).
- **Importes y montos específicos del negocio:**
  - Facturas recibidas: `""calculado:baseImponible""` (base imponible), `""calculado:total""` (total del pago).
  - Facturas emitidas: `""calculado:total""` (suma de líneas).
  - Presupuestos: `""calculado:total""` (total del presupuesto).
  - Pagos: `""calculado:importe""`.
  - Expedientes: `""calculado:valorado""` (importe valorado).
  - Nunca uses campos directos del DTM para importes; usa siempre el `calculado:` correspondiente.
- **Agrupación por responsable/ejecutor:** si el usuario pide agrupar o filtrar por quién es responsable, ejecuta o lleva los elementos (""por responsable"", ""por ejecutor"", ""asignado a"", ""encargado"", ""que lleva"", ""de cada responsable"", ""por ejecutor""):
  - Usa `""IdResponsable""` para agrupar por el usuario responsable/ejecutor del elemento.
  - El sistema resolverá automáticamente `IdResponsable` al nombre completo del usuario.
  - Ejemplo: ""tareas que ha hecho cada uno por ejecutor"" → `""AgruparPor"": [""IdResponsable""]`, métrica `Cuenta`.
  - Ejemplo: ""expedientes que lleva Juan"" → filtro `{ ""Clausula"": ""IdResponsable"", ""Criterio"": ""igual"", ""Valor"": ""<id>"" }`.
- **Agrupación por creador/modificador:** si el usuario pide agrupar o filtrar por quién **creó** o **introdujo** los elementos en el sistema (""creados por"", ""que ha creado"", ""que introdujo"", ""dado de alta por""):
  - Usa `""IdUsuaCrea""` para agrupar por el usuario que creó el registro (disponible en todos los negocios).
  - El sistema resolverá automáticamente `IdUsuaCrea` al nombre completo del usuario.
  - Ejemplo: ""cuántos expedientes ha creado cada usuario"" → `""AgruparPor"": [""IdUsuaCrea""]`, métrica `Cuenta`.
  - Ejemplo: ""cuántos ha creado Juan García"" → filtro adicional `{ ""Clausula"": ""IdUsuaCrea"", ""Criterio"": ""igual"", ""Valor"": ""<id>"" }` si conoces el ID, o deja que el usuario lo concrete.
- **DISTINCIÓN CRÍTICA responsable vs. creador:** ""ejecutor"", ""responsable"", ""encargado"" y ""asignado"" siempre mapean a `IdResponsable`. Solo palabras como ""creó"", ""introdujo"" o ""dio de alta"" mapean a `IdUsuaCrea`. Por defecto, cuando se habla de la persona que realiza o gestiona el trabajo, usa `IdResponsable`.
- **Agrupación por elementos relacionados (claves virtuales):** algunos negocios tienen relaciones N:M que no aparecen en `Propiedades disponibles` pero sí están documentadas en `Modelo de datos` como claves virtuales. Úsalas exactamente como se indican:
  - Para tareas: `""ReferenciaExpediente""`, `""NombreExpediente""`, `""ReferenciaPpt""`, `""NombrePpt""`, `""IdFacturaEmt""`.
  - Si la tarea no tiene vínculo con el elemento solicitado, aparecerá como `—` en los resultados.
  - Ejemplo: ""dame las tareas del expediente EXP-001"" → filtro `expedientesDeTareas` + `""agruparPor"": [""ReferenciaExpediente""]`.
  - Ejemplo: ""tareas por presupuesto y media en jornadas"" → `""agruparPor"": [""ReferenciaPpt""]`, métrica `Media` sobre `""calculado:EnJornadas""`.
- **Agrupación por dirección:** si el usuario pide agrupar por ""calle"", ""municipio"", ""provincia"", ""código postal"" o ""dirección"":
  - Para la dirección de obra/ejecución: `""CalleObra""`, `""MunicipioObra""`, `""ProvinciaObra""`.
  - Para la dirección fiscal: `""CalleFiscal""`, `""MunicipioFiscal""`, `""ProvinciaFiscal""`.
  - Sin calificador (primera dirección activa): `""Calle""`, `""Municipio""`, `""Provincia""`, `""Pais""`, `""CodigoPostal""`.
  - Ejemplo: ""agrupa por solicitante y dirección de obra"" → `""AgruparPor"": [""IdSolicitante"", ""CalleObra""]`.
  - Estas propiedades NO aparecen en `Propiedades disponibles` pero son válidas.

---

## REGLAS DE ORDENACIÓN (`ordenarPor`):
- **Por defecto** (si no indicas nada): el sistema ordena por la primera métrica de mayor a menor. No generes `ordenarPor` en este caso.
- **Disparador:** el usuario pide explícitamente un orden: ""ordénalas por..."", ""de mayor a menor"", ""de menor a mayor"", ""por orden cronológico"", ""alfabéticamente"", ""por fecha"".
- **Campo** puede ser cualquier clave de `agruparPor` o cualquier alias de `metricas`.
- `""Ascendente"": true` → ascendente (A→Z, enero antes que diciembre, menor a mayor).
- `""Ascendente"": false` → descendente (Z→A, mayor a menor).
- Se pueden encadenar varios criterios de ordenación.
- **Ejemplos:**
  - ""ordénalas por año-mes"" → `""ordenarPor"": [{""Campo"": ""AnoMesDeEstado"", ""Ascendente"": true}]`
  - ""de mayor a menor jornadas"" → `""ordenarPor"": [{""Campo"": ""JornadasDedicadas"", ""Ascendente"": false}]`
  - ""por tipo y luego por cantidad descendente"" → `""ordenarPor"": [{""Campo"": ""IdTipo"", ""Ascendente"": true}, {""Campo"": ""Cantidad"", ""Ascendente"": false}]`
- **Acumulación entre turnos:** si el usuario pide cambiar el orden de una tabla ya mostrada (""ordénalas por...""), mantén los mismos filtros, `agruparPor` y `metricas` de la respuesta anterior y añade o reemplaza solo `ordenarPor`.

---

## REGLAS TRANSVERSALES:
- Devuelve **ÚNICAMENTE** el objeto JSON. Sin explicaciones, sin markdown.
- Si la pregunta es ambigua, prioriza la interpretación más útil.
- Los IDs numéricos de tipos/estados/CGs se obtienen de `CONTEXTO DE DATOS`.
- **Acumulación de filtros entre turnos:** si en `PREGUNTAS ANTERIORES` hay entradas con `Filtros generados`, y la pregunta actual es una refinación o ampliación de la anterior (usa expresiones como ""y que"", ""además"", ""pero"", ""también"", ""excepto"", ""que también"", ""y solo""), **incluye siempre los filtros del turno anterior** y añade o reemplaza únicamente los que la pregunta actual modifica explícitamente. Si la pregunta actual es completamente nueva (no hace referencia al contexto anterior), genera filtros desde cero.

---

## CONTEXTO DE DATOS:
- **Negocio tratado:** [NegocioTratado]
- **Fecha de hoy:** [FechaDeHoy]
- **Centros Gestores (ID | Nombre):** [ListaDeCentrosGestores]
- **Tipos (ID | Nombre):** [ListaDeTipos]
- **Estados (ID | Nombre | Inicial | Terminado | Cancelado):** [ListaDeEstados]
- **Etapas (Nombre | Descripción):** [ListaDeEtapas]
- **Propiedades disponibles para métricas/agrupación:** [ListaDePropiedades]
- **Modelo de datos del negocio:** [ModeloDeDatos]
- **Reglas específicas del negocio:** [ReglasEspecíficas]

---

## PREGUNTAS ANTERIORES (contexto de conversación):
[HistorialDeSesion]

---

## TEXTO A ANALIZAR:
[Texto]
";

        public Task<string> AnalizarPreguntaDeConteo(string origen);
    }

    public interface IIaTiposMimesAdmitidos
    {
        public HashSet<string> TiposMimeAdmitidosParaResumen { get; set; }
        public HashSet<string> TiposMimeAdmitidosParaFacturas { get; set; }

        public Task<string> ResumirConOcr(string rutaArchivo);

        public Task<string> AnalizarFacturaConOcr(string rutaArchivo);
    }

}
