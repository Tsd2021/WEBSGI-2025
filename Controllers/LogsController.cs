using System;
using System.Collections.Generic;
using System.Web.Mvc;
using WEBSGI.Repositorio;

namespace WEBSGI.Controllers
{
    public class LogsController : Controller
    {
        private readonly RepositorioLog repositorioLog =
            new RepositorioLog();

        [HttpGet]
        public ActionResult LogsPorFecha(
            DateTime? fechaDesde,
            DateTime? fechaHasta)
        {
            DateTime desde = (fechaDesde ?? DateTime.Today).Date;
            DateTime hasta = (fechaHasta ?? DateTime.Today).Date;

            ViewBag.FechaDesde = desde.ToString("yyyy-MM-dd");
            ViewBag.FechaHasta = hasta.ToString("yyyy-MM-dd");

            List<Dictionary<string, object>> logs =
                new List<Dictionary<string, object>>();

            if (desde > hasta)
            {
                ViewBag.Error =
                    "La fecha desde no puede ser mayor a la fecha hasta.";

                return View(logs);
            }

            try
            {
                logs = repositorioLog.ObtenerRegistrosPorFecha(desde, hasta);

                ViewBag.TotalRegistros = logs.Count;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(ex.ToString());

                ViewBag.Error = "Error al obtener los registros.";
                ViewBag.TotalRegistros = 0;
            }

            return View(logs);
        }
    }
}