/// <summary>
/// Base state for AI entity spawn states selected via <c>[SubclassSelector]</c>.
/// Non-abstract so entities without a custom spawn sequence can use it as a no-op default.
/// </summary>
public class EntitySpawnStateBase : State<ControllerEntity>
{}
