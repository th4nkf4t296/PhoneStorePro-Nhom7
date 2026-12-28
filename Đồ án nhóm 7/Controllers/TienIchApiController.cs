using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Caching;
using System.Web.Http;
using System.Xml;
using Newtonsoft.Json.Linq;

namespace Đồ_án_nhóm_7.Controllers
{
    public class TienIchApiController : ApiController
    {
        private static string FetchUrl(string url, int timeoutMs = 5000)
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "GET";
            req.Timeout = timeoutMs;
            req.UserAgent = "PhoneStorePro-WebAPI/1.0";
            using (var resp = (HttpWebResponse)req.GetResponse())
            using (var stream = resp.GetResponseStream())
            using (var reader = new StreamReader(stream, Encoding.UTF8))
            {
                return reader.ReadToEnd();
            }
        }

        // GET: api/TienIch/TyGia
        [HttpGet]
        [Route("api/TienIch/TyGia")]
        public IHttpActionResult GetTyGia()
        {
            const string cacheKey = "PhoneStore_TyGia_USD";
            var cached = HttpRuntime.Cache[cacheKey];
            if (cached != null)
            {
                return Ok(cached);
            }

            const string apiUrl = "https://open.er-api.com/v6/latest/USD";
            decimal usdToVnd = 25450m;
            decimal eurToVnd = 27400m;
            decimal jpyToVnd = 168m;
            string capNhatLuc = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
            string trangThai = "Dữ liệu dự phòng (không kết nối được máy chủ tỷ giá)";

            try
            {
                string json = FetchUrl(apiUrl, 5000);
                JObject root = JObject.Parse(json);
                JToken rates = root["rates"];
                if (rates != null && rates["VND"] != null)
                {
                    usdToVnd = Math.Round((decimal)rates["VND"], 0);
                    decimal usdToEur = rates["EUR"] != null ? (decimal)rates["EUR"] : 0.93m;
                    decimal usdToJpy = rates["JPY"] != null ? (decimal)rates["JPY"] : 151m;
                    if (usdToEur > 0) eurToVnd = Math.Round(usdToVnd / usdToEur, 0);
                    if (usdToJpy > 0) jpyToVnd = Math.Round(usdToVnd / usdToJpy, 1);

                    string utc = root["time_last_update_utc"] != null ? root["time_last_update_utc"].ToString() : null;
                    if (!string.IsNullOrWhiteSpace(utc))
                    {
                        DateTime parsed;
                        if (DateTime.TryParse(utc, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out parsed))
                        {
                            capNhatLuc = parsed.ToLocalTime().ToString("dd/MM/yyyy HH:mm");
                        }
                    }
                    trangThai = "Kết nối API thành công (ExchangeRate-API)";
                }
            }
            catch
            {
                // Dùng tỷ giá dự phòng khi offline
            }

            var result = new
            {
                success = true,
                nguon = apiUrl,
                trangThai = trangThai,
                capNhatLuc = capNhatLuc,
                usdToVnd = usdToVnd,
                eurToVnd = eurToVnd,
                jpyToVnd = jpyToVnd
            };

            HttpRuntime.Cache.Insert(cacheKey, result, null, DateTime.Now.AddMinutes(15), Cache.NoSlidingExpiration);
            return Ok(result);
        }

        // GET: api/TienIch/TyGiaNganHang?nguon=VCB|DONGA&lamMoi=false
        [HttpGet]
        [Route("api/TienIch/TyGiaNganHang")]
        public IHttpActionResult GetTyGiaNganHang(string nguon = "VCB", bool lamMoi = false)
        {
            string srcKey = string.Equals((nguon ?? "VCB").Trim(), "DONGA", StringComparison.OrdinalIgnoreCase) ? "DONGA" : "VCB";
            string cacheKey = "PhoneStore_BankRate_" + srcKey;
            if (!lamMoi)
            {
                var cached = HttpRuntime.Cache[cacheKey];
                if (cached != null) return Ok(cached);
            }

            if (srcKey == "DONGA")
            {
                const string dongaUrl = "https://www.dongabank.com.vn/exchange/export";
                string trangThai = "Kết nối DongA Bank JSONP trực tiếp";
                var items = new List<object>();

                try
                {
                    ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                    var req = (HttpWebRequest)WebRequest.Create(dongaUrl);
                    req.UserAgent = "Mozilla/5.0 (compatible)";
                    req.Accept = "*/*";
                    req.Timeout = 4500;
                    req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;

                    string raw;
                    using (var resp = (HttpWebResponse)req.GetResponse())
                    using (var stream = resp.GetResponseStream())
                    using (var reader = new StreamReader(stream, Encoding.UTF8))
                    {
                        raw = reader.ReadToEnd();
                    }

                    string clean = (raw ?? "").Replace("(", "").Replace(")", "").Trim();
                    JObject root = JObject.Parse(clean);
                    JArray arr = root["items"] as JArray;
                    if (arr != null && arr.Count > 0)
                    {
                        foreach (var el in arr)
                        {
                            items.Add(new
                            {
                                maNgoaiTe = el["type"] != null ? el["type"].ToString() : "",
                                tenNgoaiTe = el["type"] != null ? el["type"].ToString() : "",
                                muaTienMat = el["muatienmat"] != null ? el["muatienmat"].ToString() : "",
                                muaChuyenKhoan = el["muack"] != null ? el["muack"].ToString() : "",
                                banRa = el["bantienmat"] != null && !string.IsNullOrEmpty(el["bantienmat"].ToString())
                                    ? el["bantienmat"].ToString()
                                    : (el["banck"] != null ? el["banck"].ToString() : "")
                            });
                        }
                    }
                }
                catch
                {
                    trangThai = "Dữ liệu chuẩn DongA JSONP (dự phòng khi offline)";
                }

                if (items.Count == 0)
                {
                    items = new List<object>
                    {
                        new { maNgoaiTe = "USD", tenNgoaiTe = "US DOLLAR", muaTienMat = "25150", muaChuyenKhoan = "25180", banRa = "25450" },
                        new { maNgoaiTe = "EUR", tenNgoaiTe = "EURO", muaTienMat = "26850", muaChuyenKhoan = "26960", banRa = "27620" },
                        new { maNgoaiTe = "GBP", tenNgoaiTe = "BRITISH POUND", muaTienMat = "31680", muaChuyenKhoan = "31820", banRa = "32590" },
                        new { maNgoaiTe = "JPY", tenNgoaiTe = "JAPANESE YEN", muaTienMat = "162.5", muaChuyenKhoan = "164.2", banRa = "170.8" },
                        new { maNgoaiTe = "AUD", tenNgoaiTe = "AUSTRALIAN DOLLAR", muaTienMat = "16420", muaChuyenKhoan = "16530", banRa = "17050" },
                        new { maNgoaiTe = "SGD", tenNgoaiTe = "SINGAPORE DOLLAR", muaTienMat = "18720", muaChuyenKhoan = "18850", banRa = "19360" },
                        new { maNgoaiTe = "CAD", tenNgoaiTe = "CANADIAN DOLLAR", muaTienMat = "18060", muaChuyenKhoan = "18170", banRa = "18710" },
                        new { maNgoaiTe = "CHF", tenNgoaiTe = "SWISS FRANC", muaTienMat = "28100", muaChuyenKhoan = "28250", banRa = "29040" },
                        new { maNgoaiTe = "CNY", tenNgoaiTe = "CHINESE YUAN", muaTienMat = "3450", muaChuyenKhoan = "3480", banRa = "3610" },
                        new { maNgoaiTe = "THB", tenNgoaiTe = "THAI BAHT", muaTienMat = "710", muaChuyenKhoan = "725", banRa = "768" }
                    };
                }

                var dongaRes = new
                {
                    success = true,
                    nguon = "DongA Bank (JSONP)",
                    dinhDang = "JSONP",
                    url = dongaUrl,
                    trangThai = trangThai,
                    capNhatLuc = DateTime.Now.ToString("dd/MM/yyyy HH:mm"),
                    count = items.Count,
                    items = items
                };
                HttpRuntime.Cache.Insert(cacheKey, dongaRes, null, DateTime.Now.AddMinutes(15), Cache.NoSlidingExpiration);
                return Ok(dongaRes);
            }

            // Vietcombank XML API (tương tự TiGiaVCBController.cs trong WebAPI_Tuan12_13)
            const string vcbUrl = "https://portal.vietcombank.com.vn/Usercontrols/TVPortal.TyGia/pXML.aspx";
            string vcbTrangThai = "Kết nối Vietcombank XML trực tiếp";
            string capNhat = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
            var vcbItems = new List<object>();

            try
            {
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                var req = (HttpWebRequest)WebRequest.Create(vcbUrl);
                req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
                req.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64)";
                req.Timeout = 4500;

                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var stream = resp.GetResponseStream())
                {
                    var doc = new XmlDocument();
                    doc.Load(stream);
                    var dtNode = doc.SelectSingleNode("/ExrateList/DateTime");
                    if (dtNode != null && !string.IsNullOrWhiteSpace(dtNode.InnerText))
                    {
                        capNhat = dtNode.InnerText.Trim();
                    }

                    var nodes = doc.SelectNodes("/ExrateList/Exrate");
                    if (nodes != null)
                    {
                        foreach (XmlNode node in nodes)
                        {
                            if (node.Attributes == null) continue;
                            vcbItems.Add(new
                            {
                                maNgoaiTe = node.Attributes["CurrencyCode"] != null ? node.Attributes["CurrencyCode"].Value : "",
                                tenNgoaiTe = node.Attributes["CurrencyName"] != null ? node.Attributes["CurrencyName"].Value.Trim() : "",
                                muaTienMat = node.Attributes["Buy"] != null ? node.Attributes["Buy"].Value : "-",
                                muaChuyenKhoan = node.Attributes["Transfer"] != null ? node.Attributes["Transfer"].Value : "-",
                                banRa = node.Attributes["Sell"] != null ? node.Attributes["Sell"].Value : "-"
                            });
                        }
                    }
                }
            }
            catch
            {
                vcbTrangThai = "Dữ liệu chuẩn Vietcombank XML (dự phòng khi offline)";
            }

            if (vcbItems.Count == 0)
            {
                vcbItems = new List<object>
                {
                    new { maNgoaiTe = "USD", tenNgoaiTe = "US DOLLAR", muaTienMat = "25,170.00", muaChuyenKhoan = "25,200.00", banRa = "25,470.00" },
                    new { maNgoaiTe = "EUR", tenNgoaiTe = "EURO", muaTienMat = "26,910.00", muaChuyenKhoan = "26,991.00", banRa = "28,350.00" },
                    new { maNgoaiTe = "GBP", tenNgoaiTe = "POUND STERLING", muaTienMat = "31,580.00", muaChuyenKhoan = "31,900.00", banRa = "32,920.00" },
                    new { maNgoaiTe = "JPY", tenNgoaiTe = "YEN", muaTienMat = "161.20", muaChuyenKhoan = "162.80", banRa = "171.40" },
                    new { maNgoaiTe = "AUD", tenNgoaiTe = "AUSTRALIAN DOLLAR", muaTienMat = "16,280.00", muaChuyenKhoan = "16,445.00", banRa = "16,970.00" },
                    new { maNgoaiTe = "SGD", tenNgoaiTe = "SINGAPORE DOLLAR", muaTienMat = "18,620.00", muaChuyenKhoan = "18,810.00", banRa = "19,410.00" },
                    new { maNgoaiTe = "KRW", tenNgoaiTe = "SOUTH KOREAN WON", muaTienMat = "16.10", muaChuyenKhoan = "17.85", banRa = "19.52" },
                    new { maNgoaiTe = "CNY", tenNgoaiTe = "YUAN RENMINBI", muaTienMat = "3,460.00", muaChuyenKhoan = "3,495.00", banRa = "3,610.00" },
                    new { maNgoaiTe = "CAD", tenNgoaiTe = "CANADIAN DOLLAR", muaTienMat = "17,740.00", muaChuyenKhoan = "17,920.00", banRa = "18,495.00" },
                    new { maNgoaiTe = "THB", tenNgoaiTe = "THAILAND BAHT", muaTienMat = "668.00", muaChuyenKhoan = "742.00", banRa = "771.00" }
                };
            }

            var vcbResult = new
            {
                success = true,
                nguon = "Vietcombank (XML)",
                dinhDang = "XML",
                url = vcbUrl,
                trangThai = vcbTrangThai,
                capNhatLuc = capNhat,
                count = vcbItems.Count,
                items = vcbItems
            };
            HttpRuntime.Cache.Insert(cacheKey, vcbResult, null, DateTime.Now.AddMinutes(15), Cache.NoSlidingExpiration);
            return Ok(vcbResult);
        }

        private static void MapWeatherCode(int code, out string weatherMain, out string weatherDesc, out string iconClass, out bool isRainy)
        {
            isRainy = false;
            switch (code)
            {
                case 0:
                    weatherMain = "Clear";
                    weatherDesc = "Trời quang, nắng đẹp";
                    iconClass = "fa-solid fa-sun text-warning";
                    break;
                case 1:
                case 2:
                    weatherMain = "Clouds";
                    weatherDesc = "Ít mây, mát mẻ";
                    iconClass = "fa-solid fa-cloud-sun text-warning";
                    break;
                case 3:
                    weatherMain = "Clouds";
                    weatherDesc = "Nhiều mây";
                    iconClass = "fa-solid fa-cloud text-secondary";
                    break;
                case 45:
                case 48:
                    weatherMain = "Fog";
                    weatherDesc = "Sương mù nhẹ";
                    iconClass = "fa-solid fa-smog text-secondary";
                    break;
                case 51:
                case 53:
                case 55:
                    weatherMain = "Drizzle";
                    weatherDesc = "Mưa phùn nhẹ";
                    iconClass = "fa-solid fa-cloud-rain text-info";
                    isRainy = true;
                    break;
                case 61:
                case 63:
                case 65:
                case 80:
                case 81:
                case 82:
                    weatherMain = "Rain";
                    weatherDesc = "Có mưa / Mưa rào";
                    iconClass = "fa-solid fa-cloud-showers-heavy text-primary";
                    isRainy = true;
                    break;
                case 95:
                case 96:
                case 99:
                    weatherMain = "Thunderstorm";
                    weatherDesc = "Có mưa dông";
                    iconClass = "fa-solid fa-cloud-bolt text-danger";
                    isRainy = true;
                    break;
                default:
                    weatherMain = "Clouds";
                    weatherDesc = "Thời tiết ổn định (" + code + ")";
                    iconClass = "fa-solid fa-cloud-sun text-info";
                    break;
            }
        }

        // GET: api/TienIch/ThoiTiet?thanhPho=HCM
        [HttpGet]
        [Route("api/TienIch/ThoiTiet")]
        public IHttpActionResult GetThoiTiet(string thanhPho = "HCM")
        {
            string cityKey = (thanhPho ?? "HCM").Trim().ToUpper();
            string cityName = "TP. Hồ Chí Minh (VN)";
            string lat = "10.8231";
            string lon = "106.6297";

            if (cityKey == "HN" || cityKey.Contains("HA NOI") || cityKey.Contains("HÀ NỘI"))
            {
                cityKey = "HN";
                cityName = "Hà Nội (VN)";
                lat = "21.0285";
                lon = "105.8542";
            }
            else if (cityKey == "DN" || cityKey.Contains("DA NANG") || cityKey.Contains("ĐÀ NẴNG"))
            {
                cityKey = "DN";
                cityName = "Đà Nẵng (VN)";
                lat = "16.0544";
                lon = "108.2022";
            }
            else if (cityKey == "CT" || cityKey.Contains("CAN THO") || cityKey.Contains("CẦN THƠ"))
            {
                cityKey = "CT";
                cityName = "Cần Thơ (VN)";
                lat = "10.0452";
                lon = "105.7469";
            }
            else if (cityKey == "HP" || cityKey.Contains("HAI PHONG") || cityKey.Contains("HẢI PHÒNG"))
            {
                cityKey = "HP";
                cityName = "Hải Phòng (VN)";
                lat = "20.8449";
                lon = "106.6881";
            }
            else
            {
                cityKey = "HCM";
            }

            string cacheKey = "PhoneStore_Weather_" + cityKey;
            var cached = HttpRuntime.Cache[cacheKey];
            if (cached != null)
            {
                return Ok(cached);
            }

            string apiUrl = "https://api.open-meteo.com/v1/forecast?latitude=" + lat
                + "&longitude=" + lon
                + "&current=temperature_2m,relative_humidity_2m,wind_speed_10m,weather_code"
                + "&hourly=temperature_2m,relative_humidity_2m,surface_pressure,wind_speed_10m,weather_code"
                + "&forecast_days=1&timezone=Asia%2FBangkok";

            string json;
            string trangThai;
            try
            {
                json = FetchUrl(apiUrl, 5000);
                trangThai = "Kết nối API thành công (Open-Meteo)";
            }
            catch
            {
                trangThai = "Dữ liệu mẫu dự phòng (không kết nối được Open-Meteo)";
                json = "{\"current\":{\"temperature_2m\":30.5,\"relative_humidity_2m\":70,\"wind_speed_10m\":9.0,\"weather_code\":2},\"hourly\":{\"time\":[\"2026-11-27T06:00\",\"2026-11-27T09:00\",\"2026-11-27T12:00\",\"2026-11-27T15:00\",\"2026-11-27T18:00\",\"2026-11-27T21:00\"],\"temperature_2m\":[26.0,29.5,32.5,31.8,28.5,27.0],\"relative_humidity_2m\":[85,72,62,65,80,86],\"surface_pressure\":[1010.8,1011.2,1011.0,1010.5,1010.7,1012.5],\"wind_speed_10m\":[6.0,7.5,8.5,7.2,4.5,6.4],\"weather_code\":[3,2,1,2,0,0]}}";
            }

            JObject root = JObject.Parse(json);
            JToken current = root["current"];

            double curTemp = current != null && current["temperature_2m"] != null ? (double)current["temperature_2m"] : 30.0;
            int curHum = current != null && current["relative_humidity_2m"] != null ? (int)current["relative_humidity_2m"] : 72;
            double curWindMs = current != null && current["wind_speed_10m"] != null ? Math.Round((double)current["wind_speed_10m"] / 3.6, 2) : 2.5;
            int curCode = current != null && current["weather_code"] != null ? (int)current["weather_code"] : 1;

            string curMain, curDesc, curIcon;
            bool curRain;
            MapWeatherCode(curCode, out curMain, out curDesc, out curIcon, out curRain);

            var duBaoGio = new List<object>();
            double nhietDoCaoNhat = double.MinValue;
            double nhietDoThapNhat = double.MaxValue;
            double tongDoAm = 0;
            double gioLonNhat = 0;
            int soMocThoiGian = 0;

            JToken hourly = root["hourly"];
            if (hourly != null)
            {
                JArray times = hourly["time"] as JArray;
                JArray temps = hourly["temperature_2m"] as JArray;
                JArray humidities = hourly["relative_humidity_2m"] as JArray;
                JArray pressures = hourly["surface_pressure"] as JArray;
                JArray winds = hourly["wind_speed_10m"] as JArray;
                JArray codes = hourly["weather_code"] as JArray;

                int count = times != null ? times.Count : 0;
                soMocThoiGian = count;
                for (int i = 0; i < count; i++)
                {
                    int wCode = codes != null && i < codes.Count ? (int)codes[i] : 0;
                    string wMain, wDesc, wIcon;
                    bool wRain;
                    MapWeatherCode(wCode, out wMain, out wDesc, out wIcon, out wRain);
                    double wKmh = winds != null && i < winds.Count ? (double)winds[i] : 0;
                    double tC = temps != null && i < temps.Count ? (double)temps[i] : 0;
                    int hum = humidities != null && i < humidities.Count ? (int)humidities[i] : 0;
                    double windMs = Math.Round(wKmh / 3.6, 2);

                    if (tC > nhietDoCaoNhat) nhietDoCaoNhat = tC;
                    if (tC < nhietDoThapNhat) nhietDoThapNhat = tC;
                    tongDoAm += hum;
                    if (windMs > gioLonNhat) gioLonNhat = windMs;

                    string nhomLoc = wRain ? "rain" : (string.Equals(wMain, "Clear", StringComparison.OrdinalIgnoreCase) ? "clear" : "clouds");

                    duBaoGio.Add(new
                    {
                        dtTxt = times[i].ToString().Replace("T", " "),
                        tempC = tC,
                        humidity = hum,
                        pressure = pressures != null && i < pressures.Count ? (double)pressures[i] : 0,
                        windSpeed = windMs,
                        weatherMain = wMain,
                        weatherDescription = wDesc,
                        iconClass = wIcon,
                        nhomLoc = nhomLoc
                    });
                }
            }

            if (soMocThoiGian == 0)
            {
                nhietDoCaoNhat = curTemp;
                nhietDoThapNhat = curTemp;
            }

            string loiKhuyen = curRain
                ? "Khu vực đang có mưa: PhoneStore Pro tự động bọc túi chống ẩm & seal nilon bảo vệ hộp máy khi giao."
                : "Thời tiết thuận lợi: Giao hỏa tốc nội thành 2h - 24h diễn ra đúng tiến độ.";

            var result = new
            {
                success = true,
                maThanhPho = cityKey,
                thanhPho = cityName,
                nguon = apiUrl,
                trangThai = trangThai,
                isRainy = curRain,
                loiKhuyenGiaoHang = loiKhuyen,
                tomTat = new
                {
                    nhietDoCaoNhat = Math.Round(nhietDoCaoNhat, 1),
                    nhietDoThapNhat = Math.Round(nhietDoThapNhat, 1),
                    doAmTrungBinh = soMocThoiGian > 0 ? Math.Round(tongDoAm / soMocThoiGian, 1) : curHum,
                    gioLonNhat = Math.Round(gioLonNhat, 2)
                },
                hienTai = new
                {
                    tempC = curTemp,
                    humidity = curHum,
                    windSpeed = curWindMs,
                    weatherMain = curMain,
                    weatherDescription = curDesc,
                    iconClass = curIcon
                },
                duBaoGio = duBaoGio
            };

            HttpRuntime.Cache.Insert(cacheKey, result, null, DateTime.Now.AddMinutes(15), Cache.NoSlidingExpiration);
            return Ok(result);
        }

        private IHttpActionResult ProxyDiaGioi(string cacheKey, string apiUrl, object fallbackData)
        {
            var cached = HttpRuntime.Cache[cacheKey];
            if (cached != null) return Ok(cached);

            try
            {
                string json = FetchUrl(apiUrl, 5000);
                JObject root = JObject.Parse(json);
                JArray data = root["data"] as JArray;
                if (data != null && data.Count > 0)
                {
                    var items = new List<object>();
                    foreach (var d in data)
                    {
                        items.Add(new
                        {
                            id = d["id"] != null ? d["id"].ToString() : "",
                            name = d["name"] != null ? d["name"].ToString() : "",
                            full_name = d["full_name"] != null ? d["full_name"].ToString() : ""
                        });
                    }
                    var okRes = new { success = true, nguon = apiUrl, data = items };
                    HttpRuntime.Cache.Insert(cacheKey, okRes, null, DateTime.Now.AddMinutes(60), Cache.NoSlidingExpiration);
                    return Ok(okRes);
                }
            }
            catch
            {
                // Fallback nếu không có internet
            }

            return Ok(new { success = true, nguon = "Dữ liệu dự phòng nội bộ", data = fallbackData });
        }

        // GET: api/TienIch/TinhThanh
        [HttpGet]
        [Route("api/TienIch/TinhThanh")]
        public IHttpActionResult GetTinhThanh()
        {
            var fallback = new[]
            {
                new { id = "79", name = "Hồ Chí Minh", full_name = "Thành phố Hồ Chí Minh" },
                new { id = "01", name = "Hà Nội", full_name = "Thành phố Hà Nội" },
                new { id = "48", name = "Đà Nẵng", full_name = "Thành phố Đà Nẵng" },
                new { id = "92", name = "Cần Thơ", full_name = "Thành phố Cần Thơ" },
                new { id = "74", name = "Bình Dương", full_name = "Tỉnh Bình Dương" },
                new { id = "75", name = "Đồng Nai", full_name = "Tỉnh Đồng Nai" }
            };
            return ProxyDiaGioi("PhoneStore_TinhThanh", "https://esgoo.net/api-tinhthanh/1/0.htm", fallback);
        }

        // GET: api/TienIch/QuanHuyen/{idTinh}
        [HttpGet]
        [Route("api/TienIch/QuanHuyen/{idTinh}")]
        public IHttpActionResult GetQuanHuyen(string idTinh)
        {
            string cleanId = Regex.Replace(idTinh ?? "79", "[^0-9]", "");
            if (string.IsNullOrEmpty(cleanId)) cleanId = "79";
            var fallback = new[]
            {
                new { id = "767", name = "Tân Phú", full_name = "Quận Tân Phú" },
                new { id = "760", name = "Quận 1", full_name = "Quận 1" },
                new { id = "766", name = "Tân Bình", full_name = "Quận Tân Bình" },
                new { id = "769", name = "Thủ Đức", full_name = "Thành phố Thủ Đức" }
            };
            return ProxyDiaGioi("PhoneStore_Quan_" + cleanId, "https://esgoo.net/api-tinhthanh/2/" + cleanId + ".htm", fallback);
        }

        // GET: api/TienIch/PhuongXa/{idQuan}
        [HttpGet]
        [Route("api/TienIch/PhuongXa/{idQuan}")]
        public IHttpActionResult GetPhuongXa(string idQuan)
        {
            string cleanId = Regex.Replace(idQuan ?? "767", "[^0-9]", "");
            if (string.IsNullOrEmpty(cleanId)) cleanId = "767";
            var fallback = new[]
            {
                new { id = "27022", name = "Tây Thạnh", full_name = "Phường Tây Thạnh" },
                new { id = "27025", name = "Sơn Kỳ", full_name = "Phường Sơn Kỳ" },
                new { id = "27019", name = "Tân Sơn Nhì", full_name = "Phường Tân Sơn Nhì" }
            };
            return ProxyDiaGioi("PhoneStore_Phuong_" + cleanId, "https://esgoo.net/api-tinhthanh/3/" + cleanId + ".htm", fallback);
        }

        // GET: api/TienIch/VietQR?soTien=100000&noiDung=DH001
        [HttpGet]
        [Route("api/TienIch/VietQR")]
        public IHttpActionResult GetVietQR(decimal soTien = 0, string noiDung = "PHONESTORE")
        {
            long amount = (long)Math.Round(Math.Max(0, soTien));
            string cleanMemo = Regex.Replace((noiDung ?? "PHONESTORE").Trim(), "[^a-zA-Z0-9 _-]", "");
            if (string.IsNullOrWhiteSpace(cleanMemo)) cleanMemo = "PHONESTORE";
            if (cleanMemo.Length > 40) cleanMemo = cleanMemo.Substring(0, 40);

            string qrUrl = "https://img.vietqr.io/image/MB-0909686868-compact2.png?amount=" + amount
                + "&addInfo=" + Uri.EscapeDataString(cleanMemo)
                + "&accountName=PHONESTORE%20PRO";

            return Ok(new
            {
                success = true,
                bankCode = "MB",
                bankName = "MB Bank (Ngân hàng Quân Đội)",
                accountNo = "0909686868",
                accountName = "PHONESTORE PRO",
                soTien = amount,
                noiDung = cleanMemo,
                qrUrl = qrUrl
            });
        }

        // GET: api/TienIch/TinhPhiShip?tinhThanh=...&quanHuyen=...&tongTien=0
        [HttpGet]
        [Route("api/TienIch/TinhPhiShip")]
        public IHttpActionResult TinhPhiShip(string tinhThanh = "", string quanHuyen = "", decimal tongTien = 0)
        {
            string tinh = (tinhThanh ?? "").Trim().ToLowerInvariant();
            string quan = (quanHuyen ?? "").Trim().ToLowerInvariant();

            bool laHcmHoacHn = tinh.Contains("hồ chí minh") || tinh.Contains("ho chi minh") || tinh.Contains("hà nội") || tinh.Contains("ha noi");
            bool laNoiThanh = laHcmHoacHn && !quan.Contains("cần giờ") && !quan.Contains("củ chi") && !quan.Contains("hóc môn") && !quan.Contains("nhà bè") && !quan.Contains("bình chánh") && !quan.Contains("ba vì") && !quan.Contains("sóc sơn");
            bool mienPhi = tongTien >= 5000000m;

            decimal phiShip = mienPhi ? 0m : (laNoiThanh ? 20000m : (laHcmHoacHn || tinh.Contains("đà nẵng") || tinh.Contains("bình dương") || tinh.Contains("đồng nai") || tinh.Contains("cần thơ") ? 30000m : 40000m));
            string khuVuc = laNoiThanh ? "Nội thành Express" : ((laHcmHoacHn || tinh.Contains("đà nẵng") || tinh.Contains("bình dương") || tinh.Contains("đồng nai") || tinh.Contains("cần thơ")) ? "Liên tỉnh nhanh" : "Toàn quốc tiêu chuẩn");
            string duKienGiao = laNoiThanh ? "Hỏa tốc 2h - 4h (trong ngày)" : (khuVuc == "Liên tỉnh nhanh" ? "Giao nhanh 24h - 36h" : "Tiêu chuẩn 2 - 3 ngày");

            return Ok(new
            {
                success = true,
                tinhThanh = string.IsNullOrWhiteSpace(tinhThanh) ? "Chưa chọn" : tinhThanh.Trim(),
                quanHuyen = string.IsNullOrWhiteSpace(quanHuyen) ? "" : quanHuyen.Trim(),
                tongTienHang = tongTien,
                mienPhiVanChuyen = mienPhi,
                phiVanChuyen = phiShip,
                khuVuc = khuVuc,
                duKienGiao = duKienGiao,
                nguongMienPhi = 5000000m
            });
        }
    }
}
