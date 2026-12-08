# Cómo definir tipos, estados y flujos en cualquier negocio

Vale para **todos los negocios con flujo (procesos)**: expedientes, tareas, registros de entrada, presupuestos, contratos, pleitos,
facturas emitidas y recibidas, pagos, remesas, pedidos, ventas, almacenes, regularizaciones, salidas y devoluciones, partes de trabajo,
planificaciones de venta, preasientos y circuitos documentales.

Cada negocio clasifica sus elementos por **tipos**. El tipo decide cómo se referencian sus
elementos, quién puede verlos y gestionarlos y, en los negocios con flujo, **en qué estado nacen**. La pantalla de tipos es la misma para
todos los negocios, con algunos campos propios de cada uno.

> **Para todo lo que explica este manual hay que ser parametrizador** (un administrador marcado como parametrizador): definir tipos,
> clases, plantillas, estados, transiciones y etapas. Sin esa marca no se podrá hacer.

## Dónde está

En el menú del módulo: **Configuración → (el negocio)**. Ahí están **Estados**, **Transiciones** y **Tipos de ...**. Por ejemplo, para
los expedientes: **Gestión Administrativa → Configuración → Expediente → Tipos de expedientes**.

## La pantalla

A la izquierda está el **árbol de tipos** (un tipo puede tener subtipos) y a la derecha el **detalle**.

- **Doble clic** en un tipo del árbol: lo abre para consultarlo o modificarlo. Un clic pliega o despliega su rama.
- Botones del pie: **Crear** (con el detalle vacío), **Copiar** (con un tipo abierto: da de alta otro con esos datos, cambie antes el
  nombre), **Modificar**, **Eliminar** y **Cancelar**.
- Filtros: por **Usuario**, **Puesto de trabajo**, **Rol**, **Modo de acceso** y **Mostrar tipos no activos**.

## ¿Cómo hago...?

### ...para definir un tipo nuevo?

Si el negocio tiene flujo, el **Estado inicial** es obligatorio: si el que necesita no existe, defina antes el flujo (más abajo).

1. Entre en **Tipos de ...** del negocio.
2. Con el detalle vacío (si hay un tipo abierto, pulse **Cancelar**), rellene los datos.
3. Pulse **Crear**.
4. Asigne a los roles los **permisos** del tipo. Sin ellos, los usuarios no podrán trabajar con sus elementos.

| Campo | Para qué sirve |
|---|---|
| **Padre** | Si es un subtipo, el tipo del que cuelga. |
| **Nombre** | Obligatorio y único. |
| **Sigla** | Obligatoria (máximo 5 caracteres): la serie con la que se referencian sus elementos. |
| **Libro de registro** | Cómo se numeran: *Por tipo*, *Por centro de gestión* o *Por centro de gestión y tipo*. Dos tipos sólo pueden compartir sigla si el libro es *Por centro de gestión*. |
| **Estado inicial** | Sólo en negocios con flujo: el estado en el que nacen los elementos del tipo. |
| **Máscara** y **Marcador** | Opcionales: expresión regular que debe cumplir el nombre de los elementos y el texto que la explica. Si hay máscara, el marcador es obligatorio. |
| **Nombre modificable** | Si se puede cambiar el nombre de un elemento ya creado. |
| **Permite crear** | Si se pueden crear elementos de este tipo. |
| **Editar tras crear** | Si, al crear un elemento, se abre su edición. |
| **Tipo activo** | Se ve al modificar. Los elementos de un tipo no activo sólo se pueden consultar. |

Cada negocio puede añadir **campos propios**. En los expedientes, por ejemplo: **Clase del expediente**, **Usa tareas**, **Usa
presupuestos**, **Contratos de venta**, **Contratos de compra**, **Cuenta de consumo** y **Cuenta de compra directa**.

Según el negocio, en el detalle del tipo hay además los apartados [Clases](#clases-del-negocio-y-del-tipo) y
[Plantillas](#plantillas-de-un-tipo).

### ...para dar permisos sobre un tipo?

Al crear el tipo se generan solos sus permisos de **Administrador**, **Gestión** y **Consulta** (y de **Interventor** en algunos
negocios). Se ven en el detalle del tipo; asígnelos a los roles que correspondan.

### ...para modificar, desactivar o eliminar un tipo?

- Abra el tipo, cambie los datos y pulse **Modificar**.
- Si ya tiene elementos, **no se puede cambiar la Sigla ni el Libro de registro**, ni eliminarlo.
- Tampoco se puede eliminar si tiene subtipos.
- Para dejar de usarlo, desmarque **Tipo activo** (sus elementos quedan sólo de consulta) o **Permite crear** (se siguen gestionando los
  que hay, pero no se crean más).

## Clases del negocio y del tipo

Las **clases** son una clasificación adicional, por debajo del tipo. Se definen **una vez en el negocio** y después se indica **qué
clases admite cada tipo**; una misma clase puede estar en varios tipos. No cambian el flujo.

Hoy las usan en sus tipos las **tareas**.

### ...para definir las clases de un negocio?

1. Entre en **Configuración → Negocios** y edite el negocio.
2. En el apartado **Clases**, pulse **Añadir clase** e indique su **Referencia** y su nombre (**Clase**).

Para dejar de usar una clase, edítela y desmarque **Activa**.

### ...para relacionar clases con un tipo?

1. Abra el tipo en **Tipos de ...**.
2. En el apartado **Clases**, pulse **Añadir clase** y elija una de las clases activas del negocio.

Al crear o editar un elemento de un tipo con clases aparece el campo **Clase**, con las que se le han relacionado. Es opcional.

## Plantillas de un tipo

Son documentos Word (`.docx`) para **imprimir** elementos de un tipo concreto. Las plantillas que valen para cualquier elemento del
negocio se definen en **Configuración → Negocios**, en el apartado **Plantillas** del negocio.

Hoy admiten plantillas por tipo las **facturas emitidas**, los **expedientes** y los **pleitos**.

### ...para añadir una plantilla a un tipo?

1. Abra el tipo en **Tipos de ...**.
2. En el apartado **Plantillas**, pulse **Añadir plantilla**.
3. Indique el **Nombre** y suba el fichero Word en **Archivo**.

Al crearla se generan solos su **permiso** (asígnelo a los roles que vayan a imprimirla) y la **acción** que obtiene sus datos, un
procedimiento de base de datos que normalmente hay que completar. Al editarla puede descargar la **Plantilla actual** y las
**Etiquetas disponibles** para escribir el Word. Ver [Diseño de plantillas](../../Guias/Dise%C3%B1o%20de%20Plantillas.md).

## Cómo definir el flujo de estados

El flujo se compone de **estados** (en qué situación está un elemento) y **transiciones** (el paso de un estado a otro). Los estados y
las transiciones son **del negocio**, no de cada tipo: el flujo de un tipo es el camino de transiciones que sale de su **Estado
inicial**. Dos tipos pueden compartir estados; si cambia uno compartido, afecta a ambos. Para que un tipo tenga un flujo independiente,
créele sus propios estados.

### 1. Crear los estados

En **Configuración → (negocio) → Estados**, cree cada estado con su **Orden**, su nombre (**Estado**) y, si corresponde, **Es inicial**,
**Es final** o **Es Cancelado**. El permiso del estado se genera solo.

### 2. Crear las transiciones

En **Configuración → (negocio) → Transiciones**, cree una por cada paso posible:

| Campo | Para qué sirve |
|---|---|
| **Origen** y **Destino** | Los estados entre los que se pasa. |
| **Transición** | El nombre de la acción que verá el usuario (p. ej. *Asignar*, *Cancelar*). |
| **Con observación** y **Asunto** | Si al aplicarla se pide un motivo; el asunto es obligatorio en ese caso. |
| **Es del sistema** | La aplica el sistema, no el usuario. |
| **Por defecto** | La que se usa con las flechas de transitar o devolver. |
| **Está activa** | Si se puede usar. |

Una transición con **acciones** asociadas no se puede eliminar: desmarque **Está activa**.

### 3. Indicar el estado inicial en el tipo

En el tipo, seleccione en **Estado inicial** el primer estado del flujo. Los elementos nuevos del tipo nacerán en él.

### 4. Asignar los estados a las etapas

El sistema decide qué se puede hacer (modificar líneas, facturar, cerrar...) según la **etapa** en la que está el elemento, no por el
nombre del estado. Las etapas son **parámetros del negocio**: añada el identificador de cada estado nuevo en el **valor** de la etapa que
le corresponda, separando varios con `;`. Ver [Parámetros de negocio](../ParametrosDeNegocio/CrudDeParametrosDeNegocio.md).

### 5. Dar permisos y comprobar

- Asigne a los roles los permisos de las **transiciones** y de los **estados**.
- En **Estados**, seleccione el estado inicial y elija en el menú **Flujo** para ver el diagrama resultante.
- Cree un elemento de prueba del tipo y recorra sus transiciones.

Ver también: [Estados](../Estados/CrudDeEstados.md) · [Transiciones](../Transiciones/CrudDeTransiciones.md)

---

#### Detalle técnico

- Controlador: `TiposDeElementoController` (Controllers/Negocio), una acción `TiposDe...` por negocio. Descriptor:
  `DescriptorDeTiposDeElemento`. Ts: `Negocio/TiposDeElemento.ts` sobre `_Formulario/Jerarquia.ts`.
- Dto: `TipoDeElementoDto` y sus herederos `TipoDe...Dto`. Reglas: `GestorDeTiposDeElemento`.
