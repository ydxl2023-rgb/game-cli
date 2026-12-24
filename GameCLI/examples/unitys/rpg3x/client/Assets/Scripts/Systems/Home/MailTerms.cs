/// <summary>Shared preview and server pricing for introductory village letters.</summary>
public static class MailTerms
{
    /// <summary>Coins paid for each delivered log.</summary>
    public const int unitPrice = 3;

    /// <summary>Evaluate a numbered choice against current spendable resources.</summary>
    /// <param name="id">Village letter identity.</param>
    /// <param name="option">One-based decision index.</param>
    /// <param name="wood">Total timber stock.</param>
    /// <param name="locked">Reserved timber.</param>
    /// <param name="logs">Signed timber change.</param>
    /// <param name="coins">Signed gold change.</param>
    /// <returns>Whether this decision is valid.</returns>
    public static bool Quote(VillageLetter id, int option, long wood, long locked, out long logs, out long coins)
    {
        logs = 0;
        coins = 0;
        switch (id)
        {
            case VillageLetter.Timber:
                if (option == 1)
                    logs = -2;
                else if (option == 2)
                    logs = -1;
                else
                    return option == 3;

                coins = -logs * unitPrice;

                return wood + logs >= locked;
            case VillageLetter.Furnace:
                if (option == 1)
                    coins = -30;

                return option == 1 || option == 2;
            case VillageLetter.Fence:
                if (option == 1)
                    logs = -8;

                return option == 1 || option == 2;
            default:
                return false;
        }
    }
}
