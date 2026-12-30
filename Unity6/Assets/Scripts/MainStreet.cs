namespace DryCreek
{
    // The three shops that sell things, and pictures of the people who run them.
    public static class MainStreet
    {
        public static int Lot(Place shop) => Town.Index(shop==Place.Store?Kind.Store:shop==Place.Smithy?Kind.Smithy:Kind.Carpenter);
        public static int Keeper(Place shop) => shop==Place.Store?4:shop==Place.Smithy?6:5;
        public static Model Person(int i) => Townsfolk.Figure(i);
    }
}
