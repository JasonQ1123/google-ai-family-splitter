using System;
using System.Collections.Generic;

namespace GoogleAiSplitter
{
    /// <summary>
    /// Google AI 订阅档位枚举。
    /// </summary>
    public enum PlanTier
    {
        Pro,
        Ultra5x,
        Ultra20x
    }

    /// <summary>
    /// 单个家庭组成员的输入数据。
    /// </summary>
    public class MemberInput
    {
        public string Name { get; set; }
        public decimal AgyCostUsd { get; set; }

        public MemberInput()
        {
            Name = "";
            AgyCostUsd = 0m;
        }

        public MemberInput(string name, decimal agyCostUsd)
        {
            Name = name;
            AgyCostUsd = agyCostUsd;
        }
    }

    /// <summary>
    /// 分账计算请求参数。
    /// </summary>
    public class CalculationRequest
    {
        public PlanTier Tier { get; set; }
        public DateTime PaymentDate { get; set; }
        public decimal ExchangeRate { get; set; }
        public string RateSourceNote { get; set; }
        public bool UseActualTotalCny { get; set; }
        public decimal ActualTotalCny { get; set; }
        public bool WaiveLeaderFixedFee { get; set; }
        public bool EnableLeaderSubsidy { get; set; }
        public decimal LeaderSubsidyPerMemberCny { get; set; }
        public List<MemberInput> Members { get; set; }

        public CalculationRequest()
        {
            Tier = PlanTier.Ultra5x;
            PaymentDate = DateTime.Today;
            ExchangeRate = 7.25m;
            RateSourceNote = "默认汇率";
            UseActualTotalCny = false;
            ActualTotalCny = 0m;
            WaiveLeaderFixedFee = false;
            EnableLeaderSubsidy = false;
            LeaderSubsidyPerMemberCny = 0m;
            Members = new List<MemberInput>();
        }
    }

    /// <summary>
    /// 单个成员的分账明细结果。
    /// </summary>
    public class MemberShareResult
    {
        public int Index { get; set; }
        public string Name { get; set; }
        public bool IsLeader { get; set; }
        public decimal AgyCostUsd { get; set; }
        public decimal AgyShareRatio { get; set; }
        public decimal FixedUsd { get; set; }
        public decimal FloatUsd { get; set; }
        public decimal TotalUsd { get; set; }
        public decimal FixedCny { get; set; }
        public decimal FloatCny { get; set; }
        public decimal SubsidyAdjustCny { get; set; }
        public decimal TotalCny { get; set; }

        public MemberShareResult()
        {
            Name = "";
        }
    }

    /// <summary>
    /// 整车汇总与明细结算结果。
    /// </summary>
    public class CalculationResult
    {
        public CalculationRequest Request { get; set; }
        public string PlanLabel { get; set; }
        public string FixedAnchorLabel { get; set; }
        public decimal OfficialTotalUsd { get; set; }
        public decimal OfficialFixedPoolUsd { get; set; }
        public decimal OfficialFloatPoolUsd { get; set; }
        public decimal EffectiveTotalCny { get; set; }
        public decimal EffectiveFixedPoolCny { get; set; }
        public decimal EffectiveFloatPoolCny { get; set; }
        public decimal ImpliedExchangeRate { get; set; }
        public decimal TotalAgyCostUsd { get; set; }
        public bool IsZeroAgyFallback { get; set; }
        public string NoticeMessage { get; set; }
        public List<MemberShareResult> Items { get; set; }
        public decimal SumTotalUsd { get; set; }
        public decimal SumTotalCny { get; set; }

        public bool HasFloatPool
        {
            get { return OfficialFloatPoolUsd > 0m; }
        }

        public CalculationResult()
        {
            PlanLabel = "";
            FixedAnchorLabel = "";
            NoticeMessage = "";
            Items = new List<MemberShareResult>();
        }
    }

    /// <summary>
    /// 持久化本地配置对象。
    /// </summary>
    public class AppConfig
    {
        public string Tier { get; set; }
        public int MemberCount { get; set; }
        public string PaymentDate { get; set; }
        public decimal ExchangeRate { get; set; }
        public string RateSourceNote { get; set; }
        public bool UseActualTotalCny { get; set; }
        public decimal ActualTotalCny { get; set; }
        public bool WaiveLeaderFixedFee { get; set; }
        public bool EnableLeaderSubsidy { get; set; }
        public decimal LeaderSubsidyPerMemberCny { get; set; }
        public string AgyBrainDir { get; set; }
        public List<MemberInput> Members { get; set; }

        public AppConfig()
        {
            Tier = "Ultra5x";
            MemberCount = 6;
            PaymentDate = DateTime.Today.ToString("yyyy-MM-dd");
            ExchangeRate = 7.25m;
            RateSourceNote = "默认汇率";
            UseActualTotalCny = false;
            ActualTotalCny = 0m;
            WaiveLeaderFixedFee = false;
            EnableLeaderSubsidy = false;
            LeaderSubsidyPerMemberCny = 5.00m;
            AgyBrainDir = "";
            Members = new List<MemberInput>();
        }
    }
}
