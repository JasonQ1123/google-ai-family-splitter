using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace GoogleAiSplitter
{
    /// <summary>
    /// 汇率查询返回结果。
    /// </summary>
    public class ExchangeRateResult
    {
        public bool Success { get; set; }
        public decimal Rate { get; set; }
        public string EffectiveDate { get; set; }
        public string SourceName { get; set; }
        public string ErrorMessage { get; set; }

        public ExchangeRateResult()
        {
            EffectiveDate = "";
            SourceName = "";
            ErrorMessage = "";
        }
    }

    /// <summary>
    /// 付款日 USD -> CNY 汇率查询服务（双接口自动兜底）。
    /// </summary>
    public static class ExchangeRateService
    {
        static ExchangeRateService()
        {
            EnsureTls12();
        }

        public static void EnsureTls12()
        {
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls;
            }
            catch
            {
                // 忽略旧环境不支持时的异常
            }
        }

        /// <summary>
        /// 异步查询指定付款日的美元兑人民币汇率。
        /// </summary>
        public static Task<ExchangeRateResult> FetchUsdToCnyAsync(DateTime paymentDate)
        {
            return Task.Factory.StartNew<ExchangeRateResult>(delegate
            {
                return FetchUsdToCny(paymentDate);
            });
        }

        /// <summary>
        /// 同步查询指定付款日的美元兑人民币汇率（jsDelivr -> Frankfurter -> jsDelivr latest）。
        /// </summary>
        public static ExchangeRateResult FetchUsdToCny(DateTime paymentDate)
        {
            EnsureTls12();
            bool isFuture = paymentDate.Date > DateTime.Today;
            DateTime targetDate = isFuture ? DateTime.Today : paymentDate.Date;
            string dateStr = targetDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            string primaryUrl = string.Format(
                "https://cdn.jsdelivr.net/npm/@fawazahmed0/currency-api@{0}/v1/currencies/usd.json",
                dateStr);
            string fallbackUrl = string.Format(
                "https://api.frankfurter.app/{0}?from=USD&to=CNY",
                dateStr);
            string latestUrl = "https://cdn.jsdelivr.net/npm/@fawazahmed0/currency-api@latest/v1/currencies/usd.json";

            string firstErr = "";
            try
            {
                string json1 = HttpGetString(primaryUrl);
                ExchangeRateResult r1 = ParseJsDelivrJson(json1);
                if (r1.Success)
                {
                    if (isFuture)
                    {
                        r1.SourceName = r1.SourceName + " (未来日期已按今日查询)";
                    }
                    return r1;
                }
                firstErr = r1.ErrorMessage;
            }
            catch (Exception ex)
            {
                firstErr = ex.Message;
            }

            string secondErr = "";
            try
            {
                string json2 = HttpGetString(fallbackUrl);
                ExchangeRateResult r2 = ParseFrankfurterJson(json2);
                if (r2.Success)
                {
                    if (isFuture)
                    {
                        r2.SourceName = r2.SourceName + " (未来日期已按今日查询)";
                    }
                    return r2;
                }
                secondErr = r2.ErrorMessage;
            }
            catch (Exception ex)
            {
                secondErr = ex.Message;
            }

            try
            {
                string json3 = HttpGetString(latestUrl);
                ExchangeRateResult r3 = ParseJsDelivrJson(json3);
                if (r3.Success)
                {
                    r3.SourceName = "jsDelivr 最新汇率 (指定日暂无数据)";
                    return r3;
                }
            }
            catch
            {
                // 最终兜底失败则汇总前两次错误信息
            }

            ExchangeRateResult failed = new ExchangeRateResult();
            failed.Success = false;
            failed.ErrorMessage = string.Format("自动查询汇率失败（主接口：{0}；备用接口：{1}），请手动输入汇率或使用实付总价。", firstErr, secondErr);
            return failed;
        }

        private static string HttpGetString(string url)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "GET";
            req.Timeout = 8000;
            req.ReadWriteTimeout = 8000;
            req.UserAgent = "GoogleAiSplitter/1.0";
            req.Accept = "application/json";

            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (Stream stream = resp.GetResponseStream())
            using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
            {
                return reader.ReadToEnd();
            }
        }

        /// <summary>
        /// 解析 jsDelivr currency-api 返回的 JSON。
        /// 示例：{"date":"2026-12-01","usd":{"cny":7.245}}
        /// </summary>
        public static ExchangeRateResult ParseJsDelivrJson(string json)
        {
            ExchangeRateResult res = new ExchangeRateResult();
            if (string.IsNullOrWhiteSpace(json))
            {
                res.Success = false;
                res.ErrorMessage = "响应内容为空";
                return res;
            }

            try
            {
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                Dictionary<string, object> root = serializer.Deserialize<Dictionary<string, object>>(json);
                if (root == null || !root.ContainsKey("usd"))
                {
                    res.Success = false;
                    res.ErrorMessage = "缺少 usd 字段";
                    return res;
                }

                Dictionary<string, object> usdDict = root["usd"] as Dictionary<string, object>;
                if (usdDict == null || !usdDict.ContainsKey("cny"))
                {
                    res.Success = false;
                    res.ErrorMessage = "缺少 cny 汇率字段";
                    return res;
                }

                decimal rate = Convert.ToDecimal(usdDict["cny"], CultureInfo.InvariantCulture);
                if (rate <= 0m)
                {
                    res.Success = false;
                    res.ErrorMessage = "汇率数值无效";
                    return res;
                }

                res.Success = true;
                res.Rate = Math.Round(rate, 4, MidpointRounding.AwayFromZero);
                res.EffectiveDate = root.ContainsKey("date") && root["date"] != null ? root["date"].ToString() : "";
                res.SourceName = "jsDelivr 汇率接口";
                return res;
            }
            catch (Exception ex)
            {
                res.Success = false;
                res.ErrorMessage = "JSON 解析失败: " + ex.Message;
                return res;
            }
        }

        /// <summary>
        /// 解析 Frankfurter API 返回的 JSON。
        /// 示例：{"amount":1.0,"base":"USD","date":"2026-12-01","rates":{"CNY":7.245}}
        /// </summary>
        public static ExchangeRateResult ParseFrankfurterJson(string json)
        {
            ExchangeRateResult res = new ExchangeRateResult();
            if (string.IsNullOrWhiteSpace(json))
            {
                res.Success = false;
                res.ErrorMessage = "响应内容为空";
                return res;
            }

            try
            {
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                Dictionary<string, object> root = serializer.Deserialize<Dictionary<string, object>>(json);
                if (root == null || !root.ContainsKey("rates"))
                {
                    res.Success = false;
                    res.ErrorMessage = "缺少 rates 字段";
                    return res;
                }

                Dictionary<string, object> ratesDict = root["rates"] as Dictionary<string, object>;
                if (ratesDict == null || !ratesDict.ContainsKey("CNY"))
                {
                    res.Success = false;
                    res.ErrorMessage = "缺少 CNY 汇率字段";
                    return res;
                }

                decimal rate = Convert.ToDecimal(ratesDict["CNY"], CultureInfo.InvariantCulture);
                if (rate <= 0m)
                {
                    res.Success = false;
                    res.ErrorMessage = "汇率数值无效";
                    return res;
                }

                res.Success = true;
                res.Rate = Math.Round(rate, 4, MidpointRounding.AwayFromZero);
                res.EffectiveDate = root.ContainsKey("date") && root["date"] != null ? root["date"].ToString() : "";
                res.SourceName = "Frankfurter (欧洲央行)";
                return res;
            }
            catch (Exception ex)
            {
                res.Success = false;
                res.ErrorMessage = "JSON 解析失败: " + ex.Message;
                return res;
            }
        }
    }
}
