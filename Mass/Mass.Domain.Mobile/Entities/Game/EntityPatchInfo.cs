namespace Mass.Domain.Mobile.Entities.Game;

public record EntityPatchInfo(int Os, string Name, string Platform, string Model, string EngineVersion, string EngineHash, string PatchVersion, string PatchHash)
{
    public static EntityPatchInfo Com4399 { get; } = new EntityPatchInfo(2, "android", "android", "Android", "3.9.15.297900", "e057f6afa55d7095e4747249ad4e2320", "3.9.25.298530", "3252f084fc1d1e2fb1cae9c7a3f99e6b2b3e7ca013bb30a74d822579860c042b");

    public static EntityPatchInfo Android { get; } = new EntityPatchInfo(2, "android", "android", "Android", "3.9.15.297907", "260a8b0499822c3f4fb4e35e8051afab", "3.9.25.298530", "3252f084fc1d1e2fb1cae9c7a3f99e6b2b3e7ca013bb30a74d822579860c042b");
}
