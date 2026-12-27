namespace Pharaoh.Game
{
    public static class Platform
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        public static bool IsBrowser => true;
#else
        public static bool IsBrowser => false;
#endif
    }
}
