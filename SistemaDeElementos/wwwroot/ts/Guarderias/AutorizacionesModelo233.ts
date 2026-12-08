namespace Guarderias {

    export function CrearCrudDeAutorizacionesModelo233(idPanelMnt: string, idPanelCreacion: string, idPanelEdicion: string, idModalBorrar: string) {
        Crud.crudMnt = new Guarderias.CrudDeAutorizacionesModelo233(idPanelMnt, idPanelCreacion, idPanelEdicion, idModalBorrar);
        window.addEventListener("load", function () { Crud.crudMnt.Inicializar(idPanelMnt); }, false);

        window.onbeforeunload = function () {
            Crud.crudMnt.AntesDeSalir();
        };
    }

    // Autorizaciones de las guarderías para el modelo 233: sólo un administrador parametrizador las crea, modifica o borra. Para el resto
    // el controlador marca la vista como SiempreEnConsulta: no se puede crear ni borrar y la edición se abre en consulta
    export class CrudDeAutorizacionesModelo233 extends Crud.CrudMnt {

        constructor(idPanelMnt: string, idPanelCreacion: string, idPanelEdicion: string, idModalBorrar: string) {
            super(idPanelMnt, idModalBorrar);
            this.crudDeCreacion = new CrudCreacionAutorizacionModelo233(this, idPanelCreacion);
            this.crudDeEdicion = new CrudEdicionAutorizacionModelo233(this, idPanelEdicion);
        }

        protected DespuesDeInicializarCrud(modoAccesoAlNegocio: ModoAcceso.enumModoDeAccesoDeDatos) {
            super.DespuesDeInicializarCrud(modoAccesoAlNegocio);
            if (this.SiempreEnConsulta) {
                ApiControl.BloquearOpcionDeMenuPorNombre(this.ZonaDeMenu, ltrMenus.BarraDeMenu.Nuevo);
                ApiControl.BloquearOpcionDeMenuPorNombre(this.ZonaDeMenu, ltrMenus.BarraDeMenu.Borrar);
                ApiControl.CambiarLiteralDeMenuPorNombre(this.ZonaDeMenu, ltrMenus.BarraDeMenu.Editar, ltrMenus.BarraDeMenu.Consultar);
            }
        }
    }

    export class CrudCreacionAutorizacionModelo233 extends Crud.CrudCreacion {

        constructor(crud: Crud.CrudMnt, idPanelCreacion: string) {
            super(crud, idPanelCreacion);
        }
    }

    export class CrudEdicionAutorizacionModelo233 extends Crud.CrudEdicion {

        constructor(crud: Crud.CrudMnt, idPanelEdicion: string) {
            super(crud, idPanelEdicion);
        }
    }
}
