using System;

namespace CsSkin.Core
{
    public interface IHandKitCounter
    {
        int Day { get; }
        bool Eligible { get; }
        string ItemState { get; set; }
        string Stock { get; set; }
    }

    public enum HandKitResult { Applied, Changed, Unavailable }

    public sealed class HandKitOrder
    {
        private readonly IHandKitCounter counter;
        private readonly string original;
        private readonly int openedDay;
        private bool closed;
        public int Dose { get; }

        public HandKitOrder(IHandKitCounter counter) : this(counter, BoxCutterTreatment.SpriteName) {}

        public HandKitOrder(IHandKitCounter counter, string sprite)
        {
            Dose = FreeCoating.Dose(sprite);
            if (Dose <= 0) throw new ArgumentException("Unsupported workpiece.", nameof(sprite));
            this.counter = counter;
            original = counter.ItemState;
            openedDay = counter.Day;
        }

        public ItemSkinState Preview(bool clip) => BoxCutterTreatment.Preview(clip);
        public void Cancel() => closed = true;

        public HandKitResult Confirm(bool clip)
        {
            if (closed || !counter.Eligible || counter.Day != openedDay || counter.ItemState != original)
                return HandKitResult.Changed;

            string previousStock = counter.Stock;
            if (!HandKitStock.Read(previousStock, out var stock) || !stock.TryReserve(openedDay, 1, Dose, out string booked))
                return HandKitResult.Unavailable;

            string encoded = Preview(clip).Encode();
            closed = true;
            try
            {
                counter.Stock = booked;
                if (counter.Stock != booked) throw new InvalidOperationException("Kit stock write did not persist.");
                counter.ItemState = encoded;
                if (counter.ItemState != encoded) throw new InvalidOperationException("Treatment write did not persist.");
            }
            catch
            {
                // Native tag validation may fail after the tag itself was written.
                if (counter.ItemState != encoded && counter.Stock == booked) counter.Stock = previousStock;
                throw;
            }
            return HandKitResult.Applied;
        }
    }
}
