using System.Collections.Generic;

/// <summary>One hero's conserved share of a completed random-battle lane.</summary>
public sealed class HomeHeroTaxSave
{
    /// <summary>Unique attempt and owned-hero income receipt.</summary>
    public string receiptId
    { get; set; }

    /// <summary>Discovery instance that produced this share.</summary>
    public string eventId
    { get; set; }

    /// <summary>Paid battle attempt that produced this share.</summary>
    public string attemptId
    { get; set; }

    /// <summary>Actual participating owned hero.</summary>
    public int heroId
    { get; set; }

    /// <summary>Frozen lane identity.</summary>
    public int lane
    { get; set; }

    /// <summary>Frozen slot used to allocate the division remainder.</summary>
    public int slot
    { get; set; }

    /// <summary>Gross gold allocated from unique killed enemy instances.</summary>
    public long gross
    { get; set; }

    /// <summary>Net gold already committed to the personal hero wallet.</summary>
    public long net
    { get; set; }

    /// <summary>Frozen floor-rounded tax withheld from gross gold.</summary>
    public long tax
    { get; set; }

    /// <summary>Assigned item quantities retained as evidence after the hero empties this bag.</summary>
    public List<FightReward> materials
    { get; set; } = new List<FightReward>();

    /// <summary>UTC ticks of the actual deposit. Zero preserves undated legacy records.</summary>
    public long submittedUtcTicks
    { get; set; }

    /// <summary>Whether a real village tax-point arrival delivered this tax.</summary>
    public bool submitted
    { get; set; }
}

/// <summary>Tax ledger owned by the existing atomic village save.</summary>
public sealed class HomeTaxSave
{
    /// <summary>Delivered tax available for manual collection.</summary>
    public long balance
    { get; set; }

    /// <summary>Number of successful nonempty manual tax collections.</summary>
    public long collections
    { get; set; }

    /// <summary>Individual conserved income and delivery receipts.</summary>
    public Dictionary<string, HomeHeroTaxSave> entries
    { get; set; } = new Dictionary<string, HomeHeroTaxSave>();

    /// <summary>Manual collection receipts that prevent repeated credits.</summary>
    public Dictionary<string, long> collectionReceipts
    { get; set; } = new Dictionary<string, long>();
}
