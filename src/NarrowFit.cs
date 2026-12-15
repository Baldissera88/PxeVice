namespace PxeVice
{
    using System;

    // Decides which items of a row do not fit and fold away, for the header buttons of the main window.
    public static class NarrowFit
    {
        // widths: every item with its margins. foldOrder: the indexes of the items that may fold, the first to go first.
        // moreWidth: the room the More button takes once anything is folded (0 when there is none). Items that are not in
        // foldOrder stay. Returns, for each item, whether it is folded.
        public static bool[] Hidden(int[] widths, int[] foldOrder, int moreWidth, int room)
        {
            bool[] hidden = new bool[widths.Length];
            int total = 0;
            foreach (int w in widths) total += w;
            if (total <= room) return hidden;
            total += moreWidth;
            foreach (int i in foldOrder)
            {
                if (total <= room) break;
                if (i < 0 || i >= widths.Length || hidden[i]) continue;
                hidden[i] = true;
                total -= widths[i];
            }
            return hidden;
        }

        // Whether a control at the right of a row goes under the text. room: the width from where the text starts; accessory:
        // the control with its margins. wrapWide: the row asks for it whenever the control takes more than half the room.
        // Any row puts it under once the text beside it would be narrower than minText, so a row of buttons never squeezes
        // its title and description into a sliver.
        public static bool AccessoryUnder(int room, int accessory, bool wrapWide, int minText)
        {
            if (accessory <= 0 || room <= 0) return false;
            if (wrapWide && accessory > room / 2) return true;
            return room - accessory < minText;
        }

        // A size that does not go past the room there is, such as a dialog on a small or a scaled screen.
        public static int Capped(int size, int room)
        {
            return room > 0 && size > room ? room : size;
        }

        // Where a window of this size starts so that it stays inside the room from min to min + room, as near to want as it can.
        public static int Inside(int want, int size, int min, int room)
        {
            int max = min + room - size;
            if (want > max) want = max;
            return want < min ? min : want;
        }
    }
}
