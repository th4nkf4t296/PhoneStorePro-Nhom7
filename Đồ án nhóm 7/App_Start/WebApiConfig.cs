using System.Web.Http;
using Newtonsoft.Json;

namespace Đồ_án_nhóm_7
{
    public static class WebApiConfig
    {
        public static void Register(HttpConfiguration config)
        {
            config.MapHttpAttributeRoutes();

            config.Routes.MapHttpRoute(
                name: "SanPhamApiAlias",    
                routeTemplate: "api/SanPham/{id}",
                defaults: new { controller = "SanPhamApi", id = RouteParameter.Optional }
            );

            config.Routes.MapHttpRoute(
                name: "DonHangApiAlias",
                routeTemplate: "api/DonHang/{id}",
                defaults: new { controller = "DonHangApi", id = RouteParameter.Optional }
            );

            config.Routes.MapHttpRoute(
                name: "DefaultApi",
                routeTemplate: "api/{controller}/{id}",
                defaults: new { id = RouteParameter.Optional }
            );

            config.Formatters.Remove(config.Formatters.XmlFormatter);
            config.Formatters.JsonFormatter.SerializerSettings.ReferenceLoopHandling = ReferenceLoopHandling.Ignore;
        }
    }
}
