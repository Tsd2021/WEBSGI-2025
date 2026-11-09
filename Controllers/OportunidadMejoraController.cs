using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using WEBSGI.Models;
using WEBSGI.Repositorio;

namespace WEBSGI.Controllers
{
    public class OportunidadMejoraController : Controller
    {
        private readonly RepositorioDocumentos _repositorioDocumentos;
        private readonly RepositorioLog _repositorioLog;
        private readonly RepositorioNoConformidad _repositorioNoConformidades;

        public OportunidadMejoraController()
        {
            _repositorioLog = new RepositorioLog();

            _repositorioDocumentos = new RepositorioDocumentos();
            _repositorioNoConformidades = new RepositorioNoConformidad();
        }

        public OportunidadMejoraController(RepositorioDocumentos repositorioDocumentos, RepositorioLog repositorioLog, RepositorioNoConformidad repositorioNoConformidad)
        {
            _repositorioDocumentos = repositorioDocumentos;
            _repositorioLog = repositorioLog;
            _repositorioNoConformidades = repositorioNoConformidad;
        }
        // GET: OportunidadMejora
        public ActionResult Index()
        {
            List<NoConformidad> lista = _repositorioNoConformidades.TraerOportunidadMejoras();

            ViewBag.Total = lista.Count();
            ViewBag.Abiertas = lista.Count(x => x.ESTADO.ToUpper() == "ABIERTA");
            ViewBag.Cerradas = lista.Count(x => x.ESTADO.ToUpper() == "CERRADA");

            var ultimas5 = lista
                .OrderByDescending(x => x.FECHA)
                .Take(5)
                .ToList();

            return View(ultimas5);
        }


        public ActionResult Buscar(DateTime fecha1, DateTime fecha2)
        {
            if (fecha1 == null || fecha2 == null)
            {
                return View();
            }
            else
            {
                var lista = _repositorioNoConformidades.TraerOportunidadesMejoraFiltradas(fecha1, fecha2);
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


        public ActionResult Editar(int id)
        {
            NoConformidad nc =
                _repositorioNoConformidades.Buscar(id);

            if (nc == null)
            {
                return HttpNotFound();
            }

            List<Normas> normas =
                _repositorioNoConformidades.TraerNromas();

            Log LL = new Log();

            int numero = Convert.ToInt32(Session["NUMERO"]);

            Usuarios usuario =
                _repositorioLog.BuscarUNO(numero);

            LL.USUARIO = usuario.Usuario;

            LL.ARCHIVO_MOVIMIENTO =
                usuario.Nombre +
                ", Entró a la Oportunidad de Mejora N" +
                nc.NUMERO;

            LL.FECHA = DateTime.Now;
            LL.IPPUBLICA = Session["IPPUBLICA"].ToString();

            _repositorioLog.Agregar(LL);

            ViewBag.Normas = new SelectList(
                normas,
                "ID",
                "NORMA"
            );

            // Recuperar las normas que ya tiene guardadas
            ViewBag.NormaActual = nc.ISO ?? "";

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

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ActualizarNoConformidad(
            NoConformidad model,
            string NormaId)
        {
            // Solo los administradores pueden modificar
            if (Session["NIVEL"] == null ||
                Session["NIVEL"].ToString() != "ADMINISTRADOR")
            {
                return new HttpStatusCodeResult(403);
            }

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

                if (string.IsNullOrWhiteSpace(model.CAUSA))
                    model.CAUSA = "";

                if (string.IsNullOrWhiteSpace(model.ACCIONCORRECTIVA))
                    model.ACCIONCORRECTIVA = "";

                if (string.IsNullOrWhiteSpace(model.NC))
                    model.NC = "";

                model.TIPO = "OPCIONMEJORA";

                // Se conserva tu lógica original
                model.CIERRE = ConvertirFecha(model.PLAZOCIERRE);

                int ret = _repositorioNoConformidades.Modificar(
                    model,
                    model.ID
                );

                if (ret != 0)
                {
                    Log LL = new Log();

                    int numero =
                        Convert.ToInt32(Session["NUMERO"]);

                    Usuarios usuario =
                        _repositorioLog.BuscarUNO(numero);

                    LL.USUARIO = usuario.Usuario;

                    LL.ARCHIVO_MOVIMIENTO =
                        usuario.Nombre +
                        ", Editó la Oportunidad de Mejora N" +
                        model.NUMERO;

                    LL.FECHA = DateTime.Now;

                    LL.IPPUBLICA =
                        Session["IPPUBLICA"].ToString();

                    _repositorioLog.Agregar(LL);

                    TempData["Mensaje"] = "Oportunidad Mejora actualizada correctamente.";
                    TempData["MensajeTipo"] = "success";

                    return RedirectToAction("Index");
                }

                ModelState.AddModelError(
                    "",
                    "No se pudo actualizar la Oportunidad Mejora."
                );
            }

            ViewBag.Normas = new SelectList(
                normas,
                "ID",
                "NORMA"
            );

            ViewBag.NormaActual = NormaId ?? "";

            return View("Editar", model);
        }

        // Acción para crear una nueva No Conformidad (GET)
        public ActionResult NuevaOportunidadMejora()
        {
            List<Normas> normas = _repositorioNoConformidades.TraerNromas();
            ViewBag.Normas = new SelectList(normas, "Id", "Norma"); // Asegura que los valores sean correctos
            return View();
        }

        // Acción POST para crear la No Conformidad

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult NuevaOportunidadMejora(
            NoConformidad model,
            string NormaId)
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

                model.ACCIONCORRECTIVA =
                    model.ACCIONCORRECTIVA ?? "";

                model.CERRADAENFECHA =
                    model.CERRADAENFECHA ?? "";

                model.OBSERVACIONES =
                    model.OBSERVACIONES ?? "";

                model.RESPONSABLE =
                    model.RESPONSABLE ?? "";

                model.CAUSA =
                    model.CAUSA ?? "";

                model.TIPO = "OPCIONMEJORA";

                int ret =
                    _repositorioNoConformidades.Agregar(model);

                if (ret != 0)
                {
                    Log LL = new Log();

                    int numero =
                        Convert.ToInt32(Session["NUMERO"]);

                    Usuarios usuario =
                        _repositorioLog.BuscarUNO(numero);

                    LL.USUARIO = usuario.Usuario;

                    LL.ARCHIVO_MOVIMIENTO =
                        usuario.Nombre +
                        ", Agregó la Oportunidad de Mejora N" +
                        model.NUMERO;

                    LL.FECHA = DateTime.Now;

                    LL.IPPUBLICA =
                        Session["IPPUBLICA"].ToString();

                    _repositorioLog.Agregar(LL);

                    TempData["Mensaje"] =
                        "Oportunidad de Mejora creada correctamente.";

                    TempData["MensajeTipo"] = "success";

                    return RedirectToAction("Index");
                }

                ModelState.AddModelError(
                    "",
                    "No se pudo crear la Oportunidad de Mejora."
                );
            }

            ViewBag.Normas = new SelectList(
                normas,
                "ID",
                "NORMA"
            );

            ViewBag.NormaActual = NormaId ?? "";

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