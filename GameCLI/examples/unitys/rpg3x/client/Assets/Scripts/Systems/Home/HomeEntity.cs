using System;
using Oathx.Entity;

/// <summary>
/// Owns the main-thread view of the authoritative Home hero without direct storage access.
/// </summary>
[Initialize]
public sealed class HomeEntity : XEntity
{
    /// <summary>
    /// Persistent player data used to initialize each scene actor.
    /// </summary>
    public HeroEntity hero
    { get; private set; }

    /// <summary>
    /// Last applied authoritative server revision.
    /// </summary>
    public long revision
    { get; private set; }

    /// <summary>
    /// Whether the server recovered a legacy backup during initial import.
    /// </summary>
    public bool recoveredFromBackup
    { get; private set; }

    /// <summary>
    /// Release client state when the application entity manager shuts down.
    /// </summary>
    public override void Destroy()
    {
        try
        {
            hero?.Destroy();
        }
        finally
        {
            hero = null;
            revision = 0;
            recoveredFromBackup = false;
            base.Destroy();
        }
    }

    /// <summary>
    /// Apply a validated server reply on the main thread, preserving the client hero identity.
    /// </summary>
    /// <param name="data">Detached authoritative snapshot.</param>
    /// <returns>Whether the reply was current enough to apply.</returns>
    public bool ApplyHero(ServerHeroData data)
    {
        if (data.revision <= 0)
            throw new InvalidOperationException("A positive server revision is required.");

        if (data.revision < revision)
            return false;

        if (hero == null)
        {
            var candidate = new HeroEntity(data.hero.heroId, data.hero.configurationId, data.hero.level);
            try
            {
                candidate.Restore(data.hero);
            }
            catch
            {
                candidate.Destroy();
                throw;
            }

            hero = candidate;
        }
        else
        {
            hero.Restore(data.hero);
        }

        hero.dirty = false;
        revision = data.revision;
        recoveredFromBackup = data.recoveredFromBackup;

        return true;
    }
}
