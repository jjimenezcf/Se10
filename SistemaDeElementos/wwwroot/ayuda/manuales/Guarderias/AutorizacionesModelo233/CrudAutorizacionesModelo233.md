# Autorizaciones Modelo 233

Cada fila del fichero del [modelo 233](../Modelo233/CrudModelo233.md) lleva la **autorización** de la guardería como centro de
educación infantil. Esta vista guarda **una autorización por sociedad** (guardería); sin ella no se puede *Crear modelo 233* de esa
sociedad.

**Quién puede hacer qué:**

- Sólo un **administrador marcado como parametrizador** puede crear, modificar o borrar autorizaciones.
- Cualquier otro usuario con acceso a la vista las **consulta**: no tiene *Nuevo* ni *Borrar* y la ficha se abre en consulta.

| Campo | Qué es |
|---|---|
| **Sociedad** | La guardería (sociedad gestionada). Sólo una autorización por sociedad; no se cambia una vez creada. |
| **Tipo** | **1 - Autorización de la autoridad educativa competente** o **2 - Otra autorización** (p. ej. licencia municipal). |
| **Autorización** | Número de la autorización. Obligatorio con tipo 1; con tipo 2 no se guarda. |
| **Expedida por** | Comunidad autónoma (o Ministerio de Educación) que la expidió. Obligatorio con tipo 1; con tipo 2 no se guarda. |
| **Válida hasta** | Fin de la autorización. Vacío si no caduca. |
| **NIF del titular** | Sólo si el titular de la autorización **no** es la propia sociedad declarante. |

## ¿Cómo hago...?

### ...para dar de alta la autorización de una guardería?

Pulse **Nuevo**, busque la **Sociedad**, elija el **Tipo** y, si es de la autoridad educativa, indique el **número** y quién la
**expidió**. Acepte. Si la sociedad ya tiene autorización se le avisa: edite la existente.

Ejemplo: guardería autorizada por la Comunidad de Madrid con el número 28012345 hasta el 31/08/2030 → Tipo *1*, Autorización
*28012345*, Expedida por *13 - Madrid*, Válida hasta *31/08/2030*. En el fichero sale `1;28012345;13;20300831;`.

### ...para cambiarla cuando se renueva?

Seleccione la autorización, edítela y cambie el número o la fecha. La siguiente generación del modelo 233 ya usa los datos nuevos (las
declaraciones ya generadas no cambian: vuelva a generarlas si aún no están presentadas).

---

#### Detalle técnico

- Controlador: `AutorizacionesModelo233Controller` (Controllers/Guarderias). Vista: `Views/Guarderias/CrudAutorizacionesModelo233.cshtml`.
  Descriptor `DescriptorDeAutorizacionesModelo233`, ts `wwwroot/ts/Guarderias/AutorizacionesModelo233.ts`.
- Datos: `GUARDERIA.AUTORIZACIONES` (`AutorizacionDelModelo233Dtm`, `INecesitaSerParametrizador`, índice único por `ID_SOCIEDAD`). Tipo
  y CCAA guardan el nombre de `enumTipoDeAutorizacion233` / `enumCcaaDelModelo233`, cuyo valor es el código del fichero de la AEAT.
- Gestor: `GestorDeAutorizacionesDelModelo233` valida los obligatorios del tipo 1 y la unicidad por sociedad; el elemento es de gestor
  sólo para el parametrizador. El controlador marca la vista `SiempreEnConsulta` para el resto y el ts bloquea *Nuevo* y *Borrar*.
- La usa `GeneradorDelModelo233.Autorizacion` (sustituye al antiguo parámetro `GUARDERIA_AUTORIZACION_DEL_MODELO233`).
