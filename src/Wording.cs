namespace PxeVice
{
    // Words that depend on the layout: the classic layout has tabs, the new layout has pages.
    public static class Wording
    {
        public static bool NewLayout;

        // "the Machines tab" in the classic layout, "the Machines page" in the new one.
        public static string Place(string name)
        {
            return "the " + name + (NewLayout ? " page" : " tab");
        }
    }
}
