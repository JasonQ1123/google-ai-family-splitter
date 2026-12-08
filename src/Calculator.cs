using System;
using System.Collections.Generic;

namespace GoogleAiSplitter
{
    /// <summary>
    /// Google AI 家庭组拼车核心计算引擎。
    /// </summary>
    public static class Calculator
    {
        public const decimal OfficialPlusFixedPoolUsdConst = 4.99m;
        public const decimal OfficialFixedPoolUsdConst = 19.99m;
        public const decimal OfficialProTotalUsdConst = 19.99m;
        public const decimal OfficialUltra5xTotalUsdConst = 99.99m;
        public const decimal OfficialUltra20xTotalUsdConst = 199.99m;

        /// <summary>
        /// 执行分账计算，确保所有分项之和与总金额在分位上严格平账。
        /// </summary>
        public static CalculationResult Calculate(CalculationRequest request)
        {
            if (request == null)
            {
                throw new ArgumentNullException("request");
            }
            if (request.Members == null || request.Members.Count < 1 || request.Members.Count > 6)
            {
                throw new ArgumentException("拼车人数必须在 1 至 6 人之间。");
            }
            if (!request.UseActualTotalCny && request.ExchangeRate <= 0m)
            {
                throw new ArgumentException("汇率必须大于 0。");
            }
            if (request.UseActualTotalCny && request.ActualTotalCny <= 0m)
            {
                throw new ArgumentException("实付人民币总价必须大于 0。");
            }
            if (request.LeaderSubsidyPerMemberCny < 0m)
            {
                throw new ArgumentException("车头管理补贴金额不能为负数。");
            }

            int n = request.Members.Count;
            decimal totalAgyCost = 0m;
            for (int i = 0; i < n; i++)
            {
                if (request.Members[i].AgyCostUsd < 0m)
                {
                    throw new ArgumentException(string.Format("第 {0} 位成员的 agy 成本不能为负数。", i + 1));
                }
                totalAgyCost += request.Members[i].AgyCostUsd;
            }

            CalculationResult result = new CalculationResult();
            result.Request = request;
            result.TotalAgyCostUsd = Math.Round(totalAgyCost, 4, MidpointRounding.AwayFromZero);

            if (request.Tier == PlanTier.Pro)
            {
                result.PlanLabel = "Google AI Pro ($19.99/月)";
                result.FixedAnchorLabel = "Plus 档";
                result.OfficialTotalUsd = OfficialProTotalUsdConst;
                result.OfficialFixedPoolUsd = OfficialPlusFixedPoolUsdConst;
            }
            else if (request.Tier == PlanTier.Ultra5x)
            {
                result.PlanLabel = "Google AI Ultra 5x ($99.99/月)";
                result.FixedAnchorLabel = "Pro 档";
                result.OfficialTotalUsd = OfficialUltra5xTotalUsdConst;
                result.OfficialFixedPoolUsd = OfficialFixedPoolUsdConst;
            }
            else
            {
                result.PlanLabel = "Google AI Ultra 20x ($199.99/月)";
                result.FixedAnchorLabel = "Pro 档";
                result.OfficialTotalUsd = OfficialUltra20xTotalUsdConst;
                result.OfficialFixedPoolUsd = OfficialFixedPoolUsdConst;
            }

            result.OfficialFloatPoolUsd = result.OfficialTotalUsd - result.OfficialFixedPoolUsd;

            if (request.UseActualTotalCny)
            {
                result.EffectiveTotalCny = Math.Round(request.ActualTotalCny, 2, MidpointRounding.AwayFromZero);
                result.EffectiveFixedPoolCny = Math.Round(
                    result.EffectiveTotalCny * (result.OfficialFixedPoolUsd / result.OfficialTotalUsd),
                    2,
                    MidpointRounding.AwayFromZero);
                result.EffectiveFloatPoolCny = result.EffectiveTotalCny - result.EffectiveFixedPoolCny;
                result.ImpliedExchangeRate = Math.Round(result.EffectiveTotalCny / result.OfficialTotalUsd, 4, MidpointRounding.AwayFromZero);
            }
            else
            {
                result.EffectiveTotalCny = Math.Round(result.OfficialTotalUsd * request.ExchangeRate, 2, MidpointRounding.AwayFromZero);
                result.EffectiveFixedPoolCny = Math.Round(result.OfficialFixedPoolUsd * request.ExchangeRate, 2, MidpointRounding.AwayFromZero);
                result.EffectiveFloatPoolCny = result.EffectiveTotalCny - result.EffectiveFixedPoolCny;
                result.ImpliedExchangeRate = request.ExchangeRate;
            }

            // 初始化成员结果行
            List<MemberShareResult> items = new List<MemberShareResult>(n);
            for (int i = 0; i < n; i++)
            {
                string rawName = request.Members[i].Name;
                string safeName = string.IsNullOrWhiteSpace(rawName)
                    ? (i == 0 ? "车头" : string.Format("成员{0}", i + 1))
                    : rawName.Trim();

                MemberShareResult item = new MemberShareResult();
                item.Index = i + 1;
                item.Name = safeName;
                item.IsLeader = (i == 0);
                item.AgyCostUsd = Math.Round(request.Members[i].AgyCostUsd, 4, MidpointRounding.AwayFromZero);
                items.Add(item);
            }

            // 1. 分配固定底费（支持车头免除固定底费）
            decimal[] fixedWeights = new decimal[n];
            for (int i = 0; i < n; i++)
            {
                if (request.WaiveLeaderFixedFee && n > 1 && i == 0)
                {
                    fixedWeights[i] = 0m;
                }
                else
                {
                    fixedWeights[i] = 1m;
                }
            }

            decimal[] fixedUsdShares = DistributeByWeights(result.OfficialFixedPoolUsd, fixedWeights, 2);
            decimal[] fixedCnyShares = DistributeByWeights(result.EffectiveFixedPoolCny, fixedWeights, 2);

            for (int i = 0; i < n; i++)
            {
                items[i].FixedUsd = fixedUsdShares[i];
                items[i].FixedCny = fixedCnyShares[i];
            }

            // 2. 分配 agy 算力浮动池（全员 0 消耗时自动转为均摊）
            decimal[] floatWeights = new decimal[n];
            if (totalAgyCost == 0m)
            {
                result.IsZeroAgyFallback = true;
                result.NoticeMessage = "提示：本月全员 agy 估算成本均为 0，算力浮动池已自动转为全员均摊。";
                for (int i = 0; i < n; i++)
                {
                    items[i].AgyShareRatio = 1m / n;
                    floatWeights[i] = 1m;
                }
            }
            else
            {
                result.IsZeroAgyFallback = false;
                result.NoticeMessage = "";
                for (int i = 0; i < n; i++)
                {
                    items[i].AgyShareRatio = request.Members[i].AgyCostUsd / totalAgyCost;
                    floatWeights[i] = request.Members[i].AgyCostUsd;
                }
            }

            decimal[] floatUsdShares = DistributeByWeights(result.OfficialFloatPoolUsd, floatWeights, 2);
            decimal[] floatCnyShares = DistributeByWeights(result.EffectiveFloatPoolCny, floatWeights, 2);

            for (int i = 0; i < n; i++)
            {
                items[i].FloatUsd = floatUsdShares[i];
                items[i].FloatCny = floatCnyShares[i];
            }

            // 3. 应用车头固定管理补贴（仅影响人民币收支，净和为 0）
            if (request.EnableLeaderSubsidy && request.LeaderSubsidyPerMemberCny > 0m && n > 1)
            {
                decimal perMemberSubsidy = Math.Round(request.LeaderSubsidyPerMemberCny, 2, MidpointRounding.AwayFromZero);
                for (int i = 1; i < n; i++)
                {
                    items[i].SubsidyAdjustCny = perMemberSubsidy;
                }
                items[0].SubsidyAdjustCny = -perMemberSubsidy * (n - 1);
            }

            // 4. 汇总每人总额与整车校验合计
            decimal sumUsd = 0m;
            decimal sumCny = 0m;
            for (int i = 0; i < n; i++)
            {
                items[i].TotalUsd = items[i].FixedUsd + items[i].FloatUsd;
                items[i].TotalCny = items[i].FixedCny + items[i].FloatCny + items[i].SubsidyAdjustCny;
                sumUsd += items[i].TotalUsd;
                sumCny += items[i].TotalCny;
            }

            result.Items = items;
            result.SumTotalUsd = sumUsd;
            result.SumTotalCny = sumCny;
            return result;
        }

        /// <summary>
        /// 按权重分配总额到指定小数位，并将舍入尾差补齐到权重最大的有效分项上，确保严格平账。
        /// </summary>
        private static decimal[] DistributeByWeights(decimal totalAmount, decimal[] weights, int decimals)
        {
            int count = weights.Length;
            decimal[] shares = new decimal[count];
            decimal weightSum = 0m;
            int maxWeightIndex = -1;
            decimal maxWeight = -1m;

            for (int i = 0; i < count; i++)
            {
                if (weights[i] > 0m)
                {
                    weightSum += weights[i];
                    if (weights[i] > maxWeight)
                    {
                        maxWeight = weights[i];
                        maxWeightIndex = i;
                    }
                }
            }

            if (weightSum <= 0m || maxWeightIndex < 0)
            {
                return shares;
            }

            decimal allocated = 0m;
            for (int i = 0; i < count; i++)
            {
                if (weights[i] > 0m)
                {
                    decimal part = Math.Round(totalAmount * (weights[i] / weightSum), decimals, MidpointRounding.AwayFromZero);
                    shares[i] = part;
                    allocated += part;
                }
            }

            decimal remainder = totalAmount - allocated;
            if (remainder != 0m)
            {
                shares[maxWeightIndex] += remainder;
            }

            return shares;
        }
    }
}
