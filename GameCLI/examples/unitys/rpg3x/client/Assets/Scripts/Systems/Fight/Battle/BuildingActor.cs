using Oathx.Battle.Maths;

namespace Oathx.Battle
{
    /// <summary>Stationary combat target with an authored planar footprint.</summary>
    public sealed class BuildingActor : XActor
    {
        /// <summary>Minimum footprint coordinate.</summary>
        public F64Vector3D min { get; set; }

        /// <summary>Maximum footprint coordinate.</summary>
        public F64Vector3D max { get; set; }

        /// <summary>Create a stationary actor.</summary>
        /// <param name="id">Stable identity.</param>
        /// <param name="camp">Owning camp.</param>
        public BuildingActor(int id, int camp) : base(id, camp)
        {
        }

        /// <summary>Find the nearest planar point on the footprint.</summary>
        /// <param name="point">Attacker position.</param>
        /// <returns>Nearest footprint point at the attacker's ground height.</returns>
        public F64Vector3D ClosestPoint(F64Vector3D point)
        {
            return new F64Vector3D(f64.Clamp(point.X, min.X, max.X), point.Y,
                f64.Clamp(point.Z, min.Z, max.Z));
        }
    }

    /// <summary>Create stationary building actors.</summary>
    public sealed class BuildingActorFactory : IActorFactory
    {
        /// <summary>Create a building without input or navigation.</summary>
        /// <param name="actorId">Stable identity.</param>
        /// <param name="campId">Owning camp.</param>
        /// <returns>New building actor.</returns>
        public IActor CreateActor(int actorId, int campId)
        {
            return new BuildingActor(actorId, campId);
        }

        /// <summary>Release factory-owned resources.</summary>
        /// <param name="actor">Removed actor.</param>
        public void DestroyActor(IActor actor)
        {
        }
    }
}
