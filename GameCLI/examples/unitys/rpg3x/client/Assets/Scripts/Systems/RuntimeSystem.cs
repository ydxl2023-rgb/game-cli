using Oathx.Core;

/// <summary>
/// Product module owned by the framework dispatcher.
/// </summary>
public abstract class RuntimeSystem : XEventModule
{
    /// <summary>
    /// Advance active product modules from the existing plugin clock.
    /// </summary>
    /// <param name="deltaTime">Elapsed application frame duration.</param>
    public virtual void Update(float deltaTime)
    {
    }
}
