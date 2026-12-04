// Propiedades de los dto (ltrPropiedades) de logística. El namespace ltrPropiedades se fusiona con el de literales_Propiedades.ts.
// Depende de literales_Basicos, literales_Enumerados y literales_Atributos.
// Orden de carga: ListaDeScripts.cs. Al definirse, un literal solo puede leer los de ficheros anteriores de esa lista.

namespace ltrPropiedades {
    export const Logistica = {
        // información contable del almacén (ver AlmacenDto)
        Almacen: {
            UsaVariacionDeExistencias: 'UsaVariacionDeExistencias',
            CuentaDeCompras: 'CuentaDeCompras',
            CuentaDeDevoluciones: 'CuentaDeDevoluciones'
        },
        Pedido: {
            idExpediente: 'idexpediente',
            Expediente: 'Expediente',
            IdAlmacen: 'IdAlmacen',
            Almacen: 'Almacen',
            IdProveedor: 'idproveedor',
            Etapas: 'Etapas',
            Contrato: 'Contrato',
            IdNaturaleza: 'IdNaturaleza',
            IdUnidadDelProveedor: 'IdUnidadDelProveedor',
            ConceptoDelProveedor: 'ConceptoDelProveedor',
            BiPropuestoDelProveedor: 'BiPropuestoDelProveedor',
            UsaTarifaDelProveedor: 'UsaTarifaDelProveedor',
            SelectorNaturaleza: 'Naturaleza',
            ClaseDeLinea: 'ClaseDeLinea',
            PedidoEl: 'PedidoEl',
            EntregarEl: 'EntregarEl',
            RecibidoEl: 'RecibidoEl',
            CerradoEl: 'CerradoEl',
            eMail: 'eMail',
            Indicadores: {
                Naturaleza: 'Naturaleza',
                UnidadDeMedida: 'UnidadDeMedida',
                TipoDeLinea: 'TipoDeLinea'
            },
            linea: {
                orden: 'orden',
                tipoDeLinea: 'TipoDeLinea',
                concepto: 'concepto',
                unitario: 'unitario',
                descuentoPorLinea: 'descuento',
                ImporteSinDto: 'ImporteSinDto',
                ImporteDeDto: 'ImporteDeDto',
                ImporteDeLinea: 'ImporteDeLinea',
                precio: 'precio',
                cantidad: 'cantidad',
                naturaleza: 'Naturaleza',
                unidad: 'Unidad',
                CantidadPendiente: 'CantidadPendiente'
            },
            RecepcionarLinea: {
                IdLineaPedido: 'IdLineaPedido',
                Cantidad: 'Cantidad',
                Precio: 'Precio',
                Descuento: 'Descuento',
                ImporteEntregado: 'ImporteEntregado',
                IdAlmacen: 'IdAlmacen',
                Almacen: 'Almacen',
                IdExpediente: 'IdExpediente',
                Expediente: 'Expediente',
                RecepcionadaEl: 'RecepcionadaEl'
            },
            RecepcionarPedido: {
                IdPedido: 'IdPedido',
                RecepcionadoEl: 'RecepcionadoEl'
            },
            DevolverEntrega: {
                IdLineaPedido: 'IdLineaPedido',
                Cantidad: 'Cantidad',
                Precio: 'Precio',
                Descuento: 'Descuento',
                Importe: 'Importe',
                DevueltaEl: 'DevueltaEl',
                IdAlmacen: 'IdAlmacen',
                IdExpediente: 'IdExpediente',
                Motivo: 'Motivo'
            },
            // filas del grid de entregas (EntregaDeUnPedidoDto)
            Entrega: {
                IdLinea: 'IdLinea',
                RecepcionadaEl: 'RecepcionadaEl',
                Cantidad: 'Cantidad',
                Precio: 'Precio',
                Descuento: 'Descuento',
                IdAlmacen: 'IdAlmacen',
                Almacen: 'Almacen',
                IdExpediente: 'IdExpediente',
                Expediente: 'Expediente',
                CantidadDevuelta: 'CantidadDevuelta',
                Contabilizada: 'Contabilizada'
            },
            // filas del grid de devoluciones (DevolucionDeUnPedidoDto)
            Devolucion: {
                DevueltaEl: 'DevueltaEl',
                Cantidad: 'Cantidad',
                Precio: 'Precio',
                Descuento: 'Descuento',
                IdAlmacen: 'IdAlmacen',
                Almacen: 'Almacen',
                IdExpediente: 'IdExpediente',
                Expediente: 'Expediente',
                Motivo: 'Motivo',
                Contabilizada: 'Contabilizada'
            }
        },
        // filtros del crud de movimientos de almacén (ver ltrDeUnMovimientoDeAlmacen)
        MovimientosDeAlmacen: {
            FiltroPorAlmacen: 'FiltroPorAlmacen'
        },
        Inventario: {
            FiltroPorFechaDeInventario: 'FiltroPorFechaDeInventario',
            FiltroPorAlmacen: 'FiltroPorAlmacen',
            // propiedad del almacén en la modal de preparar el recuento (ver PrepararRecuentoDto)
            AlmacenDelRecuento: 'Almacen',
            // clase de regularización para la que se prepara el Excel
            ClaseDelRecuento: 'Clase',
            // propiedades de la modal de venta de material (ver CrearVentaDto)
            Venta: {
                IdAlmacen: 'IdAlmacen',
                IdUnitario: 'IdUnitario',
                Cliente: 'Cliente',
                Fecha: 'Fecha',
                Cantidad: 'Cantidad',
                Precio: 'Precio',
                Total: 'Total',
                Servido: 'Servido',
                Facturar: 'Facturar'
            },
            // propiedades de la modal de salida a obra (ver CrearSalidaDeObraDto)
            SalidaAObra: {
                IdAlmacen: 'IdAlmacen',
                IdUnitario: 'IdUnitario',
                Expediente: 'Expediente',
                Fecha: 'Fecha',
                Cantidad: 'Cantidad',
                Coste: 'Coste'
            }
        },
        Regularizacion: {
            Almacen: 'almacen',
            tipo: {
                Clase: 'ClaseDeRegularizacion'
            },
            Recuento: {
                IdRegularizacion: 'IdRegularizacion',
                Fecha: 'Fecha'
            },
            linea: {
                orden: 'orden',
                fecha: 'fecha',
                unitario: 'unitario',
                cantidad: 'cantidad',
                precio: 'precio',
                total: 'total'
            }
        },
        Venta: {
            Almacen: 'almacen',
            IdCliente: 'idcliente',
            linea: {
                orden: 'orden',
                unitario: 'unitario',
                cantidad: 'cantidad',
                precio: 'precio',
                descuento: 'descuento',
                stock: 'stock',
                importe: 'importe',
                cantidadDevuelta: 'cantidaddevuelta',
                // checks de la modal de crear (ver Logistica.Dsa_AlCambiarLineaServida)
                darPorServido: 'darporservido',
                darPorPrefacturado: 'darporprefacturado'
            },
            DevolverLinea: {
                IdLineaDeVenta: 'IdLineaDeVenta',
                Cantidad: 'Cantidad',
                Precio: 'Precio',
                Descuento: 'Descuento',
                Importe: 'Importe',
                IdDevolucion: 'IdDevolucion',
                Devolucion: 'Devolucion'
            },
            // grid de devoluciones de la edición del documento de venta (ver DescriptorDeVentas.DescriptorDeDevolucionesDeUnaVenta)
            Devolucion: {
                IdDevolucion: 'IdDevolucion',
                idElemento: 'idelemento',
                aceptada: 'aceptada',
                cancelada: 'cancelada',
                devolucion: 'devolucion',
                Aceptar: 'Aceptar',
                Cancelar: 'Cancelar'
            },
            ModificarLineaServida: {
                IdLineaDeVenta: 'IdLineaDeVenta',
                Descuento: 'Descuento',
                Cantidad: 'Cantidad',
                Precio: 'Precio',
                Importe: 'Importe'
            },
            // parámetros de epStockAFecha (ver VentasController y Logistica.Dsa_LeerStock)
            StockAFecha: {
                IdElemento: 'IdElemento',
                IdUnitario: 'IdUnitario',
                ServidoEl: 'ServidoEl'
            },
            ServidoEl: 'servidoel',
            // modal de "Cambiar datos" del menú de edición (ver CambiarDatosDeVentaDto) y lo que se lee del documento de venta editado
            CambiarDatos: {
                IdElemento: 'IdElemento',
                Nombre: 'Nombre',
                Cliente: 'Cliente',
                ServidoEl: 'ServidoEl',
                tieneDevoluciones: 'tienedevoluciones',
                idFacturaEmt: 'idfacturaemt'
            }
        },
        DevolucionDeVenta: {
            FiltroEnTramitacion: 'FiltroEnTramitacion',
            FiltroPorCliente: 'FiltroPorCliente',
            linea: {
                orden: 'orden',
                venta: 'venta',
                lineaDeVenta: 'lineadeventa',
                cantidad: 'cantidad',
                precio: 'precio',
                descuento: 'descuento',
                importe: 'importe'
            }
        },
        // salidas de obra (ver Logistica/SalidasDeObra.ts)
        SalidaDeObra: {
            EntregarlaEl: 'entregarlael',
            esAlmacenero: 'esalmacenero',
            // almacén elegido, para buscar sólo los expedientes de su sociedad (ver ltrDeUnExpediente.IdAlmacenDeLaSalida)
            IdAlmacenDeLaSalida: 'IdAlmacenDeLaSalida',
            Almacen: 'almacen',
            linea: {
                orden: 'orden',
                unitario: 'unitario',
                cantidad: 'cantidad',
                precio: 'precio',
                servida: 'servida',
                servidaEl: 'servidael',
                idUnitario: 'idunitario',
                // checks de la modal de crear (ver Logistica.Dso_AlCambiarSolicitado)
                darPorSolicitado: 'darporsolicitado',
                darPorServido: 'darporservido',
                cerrarDocumento: 'cerrardocumento',
                stock: 'stock',
                importe: 'importe',
                devuelto: 'devuelto'
            },
            // parámetros de epStockYPrecio (ver SalidasDeObraController)
            StockYPrecio: {
                IdElemento: 'IdElemento',
                IdUnitario: 'IdUnitario',
                ServidaEl: 'ServidaEl'
            },
            ServicioParcial: {
                IdLinea: 'IdLinea',
                // restrictores de la modal de entrega parcial (ver ServicioParcialDto)
                IdAlmacen: 'IdAlmacen',
                IdExpediente: 'IdExpediente',
                IdUnitario: 'IdUnitario',
                Fecha: 'Fecha',
                Stock: 'Stock',
                Cantidad: 'Cantidad'
            },
            DevolverSobrante: {
                IdLinea: 'IdLinea',
                Fecha: 'Fecha',
                Cantidad: 'Cantidad',
                Precio: 'Precio'
            },
            Sobrante: {
                Id: 'Id'
            }
        },
        // devoluciones de obra (ver Logistica/DevolucionesDeObra.ts)
        DevolucionDeObra: {
            esAlmacenero: 'esalmacenero',
            Almacen: 'almacen',
            // línea sobre la que se ejecuta una acción (ver ltrDeUnaDevolucionDeObra.IdLinea)
            IdLinea: 'IdLinea',
            idExpediente: 'idexpediente',
            devueltoEl: 'devueltoel',
            linea: {
                orden: 'orden',
                unitario: 'unitario',
                devueltaEl: 'devueltael',
                cantidad: 'cantidad',
                precio: 'precio',
                enviado: 'enviado',
                recibido: 'recibido',
                cerrarDocumento: 'cerrardocumento',
                recibida: 'recibida',
                recibidaEl: 'recibidael'
            },
            // parámetros de epObtenerStockyPmp (ver DevolucionesDeObraController)
            StockYPmp: {
                IdExpediente: 'IdExpediente',
                IdUnitario: 'IdUnitario',
                DevueltaEl: 'DevueltaEl'
            }
        },
    };
}
