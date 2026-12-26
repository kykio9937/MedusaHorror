namespace MedusaHorror.Core
{
    /// <summary>
    /// 对外品牌与内部工程标识。C# 命名空间和旧存档键保持兼容，避免破坏场景序列化与已有存档。
    /// </summary>
    public static class GameIdentity
    {
        public const string InternalName = "EmberFrontier";
        public const string DisplayName = "余烬边界";
        public const string EnglishDisplayName = "Ember Frontier";
    }
}
