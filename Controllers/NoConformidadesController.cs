using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Policy;
using System.Web;
using System.Web.Mvc;
using System.Windows.Forms;
using MathNet.Numerics.Distributions;
using WEBSGI.Models;
using WEBSGI.Repositorio;

namespace WEBSGI.Controllers
{
    public class NoConformidadesController : Controller
    {
        private readonly RepositorioDocumentos _repositorioDocumentos;
        private readonly RepositorioLog _repositorioLog;
        private readonly RepositorioNoConformidad _repositorioNoConformidades;

        public NoConformidadesController()
        {
            _repositorioLog = new RepositorioLog(); 

            _repositorioDocumentos = new RepositorioDocumentos();
            _repositorioNoConformidades = new RepositorioNoConformidad();
        }

        public NoConformidadesController(RepositorioDocumentos repositorioDocumentos, RepositorioLog repositorioLog, RepositorioNoConformidad repositorioNoConformidad)
        {
            _repositorioDocumentos = repositorioDocumentos;
            _repositorioLog = repositorioLog;
            _repositorioNoConformidades = repositorioNoConformidad;
        }
        // GET: NoConformidades
        public ActionResult Index()
        {

           

            List<NoConformidad> lista = _repositorioNoConformidades.TraerNoConformidades();

            ViewBag.Total = lista.Count();
            ViewBag.Abiertas = lista.Count(x => x.ESTADO.ToUpper() == "ABIERTA");
            ViewBag.Cerradas = lista.Count(x => x.ESTADO.ToUpper() == "CERRADA");

            return View(lista);
        }


        public ActionResult Buscar(DateTime fecha1, DateTime fecha2)
        {
            if(fecha1 == null|| fecha2 == null)
            {
                return View();
            }
            else
            {
               var lista = _repositorioNoConformidades.TraerNoConformidadesFiltradas(fecha1, fecha2);
                ViewBag.Total = lista.Count();
                ViewBag.Abiertas = lista.Count(x => x.ESTADO.ToUpper() == "ABIERTA");
                ViewBag.Cerradas = lista.Count(x => x.ESTADO.ToUpper() == "CERRADA");
                return View("Index",lista);
            }
        }

        public ActionResult ObtenerNoConformidad(int id)
        {
            NoConformidad nc = _repositorioNoConformidades.Buscar(id);
            return View(nc);
        }

  

        private DateTime ConvertirFecha(DateTime? fecha)
        {
            if (fecha.HasValue)
            {
                return fecha.Value.Date; // Devuelve la fecha con la hora a 00:00:00
            }
            else
            {
                return DateTime.MinValue; // O cualquier otro valor predeterminado que desees
            }
        }

        public ActionResult Editar(int id)
        {
            NoConformidad nc = _repositorioNoConformidades.Buscar(id);

            if (nc == null)
            {
                return HttpNotFound();
            }

            Log LL = new Log();

            int numero = Convert.ToInt32(Session["NUMERO"]);
            Usuarios usuario = _repositorioLog.BuscarUNO(numero);

            LL.USUARIO = usuario.Usuario;
            LL.ARCHIVO_MOVIMIENTO =
                usuario.Nombre + ", vio la No Conformidad N" + nc.NUMERO;
            LL.FECHA = DateTime.Now;
            LL.IPPUBLICA = Session["IPPUBLICA"].ToString();

            _repositorioLog.Agregar(LL);

            List<Normas> normas =
                _repositorioNoConformidades.TraerNromas();

            ViewBag.Normas = new SelectList(
                normas,
                "ID",
                "NORMA"
            );

            // Mostrar las ISO guardadas en la No Conformidad
            ViewBag.NormaActual = nc.ISO ?? "";

            return View(nc);
        }



        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ActualizarNoConformidad(NoConformidad model,string NormaId)
        {
            List<Normas> normas =
                _repositorioNoConformidades.TraerNromas();

            string isoNormalizadas;

            if (!TryNormalizarNormas(
                NormaId,
                normas,
                out isoNormalizadas))
            {
                ModelState.AddModelError(
                    "NormaId",
                    "Debe seleccionar normas ISO válidas."
                );
            }
            else
            {
                model.ISO = isoNormalizadas;
            }

            if (ModelState.IsValid)
            {
                model.FECHA = ConvertirFecha(model.FECHA);

                model.PLAZOCIERRE =
                    ConvertirFecha(model.PLAZOCIERRE);

                model.ACCIONPLAZOCIERRE =
                    ConvertirFecha(model.PLAZOCIERRE);

                if (string.IsNullOrWhiteSpace(model.CERRADAENFECHA))
                    model.CERRADAENFECHA = "";

                if (string.IsNullOrWhiteSpace(model.OBSERVACIONES))
                    model.OBSERVACIONES = "";

                if (string.IsNullOrWhiteSpace(model.RESPONSABLE))
                    model.RESPONSABLE = "";

                model.TIPO = "NOCONFORMIDAD";

                int ret = _repositorioNoConformidades.Modificar(
                    model,
                    model.ID
                );

                if (ret != 0)
                {
                    TempData["Mensaje"] =
                        "No Conformidad actualizada correctamente.";

                    TempData["TipoMensaje"] = "success";

                    Log LL = new Log();

                    int numero = Convert.ToInt32(Session["NUMERO"]);
                    Usuarios usuario = _repositorioLog.BuscarUNO(numero);

                    LL.USUARIO = usuario.Usuario;

                    LL.ARCHIVO_MOVIMIENTO =
                        usuario.Nombre +
                        ", Editó la No Conformidad N" +
                        model.NUMERO;

                    LL.FECHA = DateTime.Now;
                    LL.IPPUBLICA = Session["IPPUBLICA"].ToString();

                    _repositorioLog.Agregar(LL);

                    return RedirectToAction("Index");
                }

                TempData["Mensaje"] =
                    "No se pudo actualizar la No Conformidad.";

                TempData["TipoMensaje"] = "error";
            }

            // Recuperar la vista de edición con sus valores
            ViewBag.Normas = new SelectList(
                normas,
                "ID",
                "NORMA"
            );

            ViewBag.NormaActual = NormaId ?? "";

            return View("Editar", model);
        }

        // Acción para crear una nueva No Conformidad (GET)
        public ActionResult NuevaNoConformidad()
        {

            List<Normas> normas = _repositorioNoConformidades.TraerNromas();
            ViewBag.Normas = new SelectList(normas, "Id", "Norma"); // Asegura que los valores sean correctos

            return View();
        }

        // Acción POST para crear la No Conformidad

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult NuevaNoConformidad(NoConformidad model,string NormaId)
        {
            List<Normas> normas =
                _repositorioNoConformidades.TraerNromas();

            string isoNormalizadas;

            if (!TryNormalizarNormas(
                NormaId,
                normas,
                out isoNormalizadas))
            {
                ModelState.AddModelError(
                    "NormaId",
                    "Debe seleccionar normas ISO válidas."
                );
            }
            else
            {
                model.ISO = isoNormalizadas;
            }

            if (ModelState.IsValid)
            {
                model.FECHA = ConvertirFecha(model.FECHA);

                model.PLAZOCIERRE =
                    ConvertirFecha(model.PLAZOCIERRE);

                model.ACCIONPLAZOCIERRE =
                    ConvertirFecha(model.PLAZOCIERRE);

                model.CERRADAENFECHA =
                    model.CERRADAENFECHA ?? "";

                model.OBSERVACIONES =
                    model.OBSERVACIONES ?? "";

                model.RESPONSABLE =
                    model.RESPONSABLE ?? "";

                model.ACCIONCORRECTIVA =
                    model.ACCIONCORRECTIVA ?? "";

                model.CAUSAACCIONINMEDIATA =
                    model.CAUSAACCIONINMEDIATA ?? "";

                model.CAUSA =
                    model.CAUSA ?? "";

                model.NUMERO =
                    model.NUMERO ?? "";

                model.TIPO = "NOCONFORMIDAD";

                int ret =
                    _repositorioNoConformidades.Agregar(model);

                if (ret != 0)
                {
                    Log LL = new Log();

                    int numeroUsuario =
                        Convert.ToInt32(Session["NUMERO"]);

                    Usuarios usuario =
                        _repositorioLog.BuscarUNO(numeroUsuario);

                    LL.USUARIO = usuario.Usuario;

                    LL.ARCHIVO_MOVIMIENTO =
                        usuario.Nombre +
                        ", Agregó una nueva No Conformidad N° " +
                        model.NUMERO;

                    LL.FECHA = DateTime.Now;
                    LL.IPPUBLICA =
                        Session["IPPUBLICA"].ToString();

                    _repositorioLog.Agregar(LL);

                    TempData["Mensaje"] =
                        "No Conformidad creada correctamente.";

                    return RedirectToAction("Index");
                }

                ModelState.AddModelError(
                    "",
                    "No se pudo crear la No Conformidad."
                );
            }

            ViewBag.Normas = new SelectList(
                normas,
                "ID",
                "NORMA"
            );

            return View(model);
        }



        private bool TryNormalizarNormas(
            string texto,
            List<Normas> normas,
            out string resultado)
        {
            resultado = "";

            if (string.IsNullOrWhiteSpace(texto))
                return false;

            string[] seleccionadas = texto.Split(',');

            List<string> nombres = new List<string>();

            foreach (string seleccionada in seleccionadas)
            {
                string nombre = seleccionada.Trim();

                if (string.IsNullOrWhiteSpace(nombre))
                    return false;

                Normas norma = normas.FirstOrDefault(n =>
                    string.Equals(
                        n.NORMA,
                        nombre,
                        StringComparison.OrdinalIgnoreCase
                    )
                );

                if (norma == null)
                    return false;

                if (!nombres.Any(n =>
                    string.Equals(
                        n,
                        norma.NORMA,
                        StringComparison.OrdinalIgnoreCase
                    )))
                {
                    nombres.Add(norma.NORMA);
                }
            }

            resultado = string.Join(", ", nombres);

            return nombres.Count > 0;
        }


    }
}