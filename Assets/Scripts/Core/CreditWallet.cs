using System;

namespace SlotGame
{
    /// <summary>The only place the player's balance changes.</summary>
    public sealed class CreditWallet
    {
        /// <summary>Raised after every change: (oldBalance, newBalance).</summary>
        public event Action<int, int> BalanceChanged;

        public int Balance { get; private set; }

        public CreditWallet(int startingBalance)
        {
            if (startingBalance < 0) throw new ArgumentOutOfRangeException("startingBalance");
            Balance = startingBalance;
        }

        /// <summary>Takes credits if the balance covers them. Returns false and changes nothing otherwise.</summary>
        public bool TryDebit(int amount)
        {
            if (amount <= 0 || amount > Balance) return false;
            Set(Balance - amount);
            return true;
        }

        public void Credit(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException("amount");
            if (amount == 0) return;
            Set(checked(Balance + amount));
        }

        public void Reset(int startingBalance)
        {
            if (startingBalance < 0) throw new ArgumentOutOfRangeException("startingBalance");
            Set(startingBalance);
        }

        private void Set(int newBalance)
        {
            int old = Balance;
            Balance = newBalance;
            Action<int, int> handler = BalanceChanged;
            if (handler != null) handler(old, newBalance);
        }
    }
}
