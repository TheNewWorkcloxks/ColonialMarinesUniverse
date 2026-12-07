using Content.Shared._RMC14.Areas;
using Content.Server.Polymorph.Systems;
using Content.Shared._RMC14.Atmos;
using Content.Shared._RMC14.Explosion;
using Content.Shared._RMC14.OnCollide;
using Content.Shared._RMC14.TacticalMap;
using Content.Shared._RMC14.WeedKiller;
using Content.Shared._RMC14.Xenonids;
using Content.Shared._RMC14.Xenonids.Construction;
using Content.Shared._RMC14.Xenonids.Construction.Nest;
using Content.Shared._RMC14.Xenonids.Egg;
using Content.Shared._RMC14.Xenonids.Hive;
using Content.Shared._RMC14.Xenonids.Weeds;
using Content.Shared.CMU14.SelfDestruct;
using Content.Shared.CMU14.Threats.Mobs.Biomorph;
using Content.Shared.CMU14.ZLevels.Core.EntitySystems;
using Content.Shared.Doors;
using Content.Shared.Doors.Components;
using Content.Shared.Doors.Systems;
using Content.Shared.GameTicking;
using Content.Shared.Gibbing;
using Content.Shared.Interaction;
using Content.Shared.Mind;
using Content.Shared.Mobs.Components;
using Content.Shared.Popups;
using Content.Shared.Roles.Jobs;
using Robust.Server.Audio;
using Robust.Shared.Audio;
using Robust.Shared.Map;
using Robust.Shared.Timing;

namespace Content.Server.CMU14.SelfDestruct;

public sealed partial class CMUSelfDestructSystem : EntitySystem
{
    [Dependency] private SharedMindSystem _mind = default!;
    [Dependency] private SharedJobSystem _jobs = default!;
    [Dependency] private CMUSharedZLevelsSystem _levels = default!;
    [Dependency] private SharedDoorSystem _doors = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private AudioSystem _audio = default!;
    [Dependency] private AreaSystem _areas = default!;
    [Dependency] private SharedRMCFlammableSystem _fire = default!;
    [Dependency] private SharedOnCollideSystem _collide = default!;
    [Dependency] private GibbingSystem _gib = default!;
    [Dependency] private SharedRMCExplosionSystem _explosion = default!;
    [Dependency] private PolymorphSystem _polymorph = default!;
    [Dependency] private SharedUserInterfaceSystem _ui = default!;

    private readonly List<Sequence> _sequences = new();
    private sealed class Sequence(EntityUid map, EntityCoordinates origin, TimeSpan start, List<EntityUid> audio)
    {
        public EntityUid Map = map;
        public EntityCoordinates Origin = origin;
        public TimeSpan Start = start;
        public List<EntityUid> Audio = audio;
        public bool Closed;
        public bool Detonated;
    }

    private static readonly HashSet<string> AllowedJobs = new()
    {
        "AU14JobCivilianCorporateLiaison", "AU14JobCivilianCorporateAssistant", "CMLiaison", "RMCPMCLeader",
        "AU14JobGOVFORAdjutant", "AU14JobGOVFORPlatCo", "AU14JobGOVFORPlatOp", "AU14JobGOVFOROfficerIntel",
        "CMCommandingOfficer", "CMStaffOfficer", "CMIntelOfficer"
    };

    public override void Initialize()
    {
        SubscribeLocalEvent<CMUSelfDestructConsoleComponent, ActivateInWorldEvent>(OnActivate);
        SubscribeLocalEvent<CMUSelfDestructConsoleComponent, BoundUserInterfaceMessageAttempt>(OnUiMessageAttempt);
        SubscribeLocalEvent<CMUSelfDestructConsoleComponent, CMUSelfDestructStartMessage>(OnStartMessage);
        SubscribeLocalEvent<CMUSelfDestructPodlockComponent, BeforeDoorOpenedEvent>(OnOpen);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRestart);
    }

    private void OnOpen(Entity<CMUSelfDestructPodlockComponent> ent, ref BeforeDoorOpenedEvent args)
    {
        if (ent.Comp.Locked)
            args.Cancel();
    }

    internal bool Authorized(EntityUid user)
    {
        return _mind.TryGetMind(user, out var mind, out _) &&
               _jobs.MindTryGetJobId(mind, out var job) && job is { } id && AllowedJobs.Contains(id);
    }

    private void OnActivate(Entity<CMUSelfDestructConsoleComponent> ent, ref ActivateInWorldEvent args)
    {
        if (args.Handled || !args.Complex)
            return;
        args.Handled = true;
        if (!Authorized(args.User))
        {
            _popup.PopupEntity(Loc.GetString("cmu-self-destruct-access-denied"), ent, args.User);
            return;
        }

        RefreshUi(ent);
        _ui.TryOpenUi(ent.Owner, CMUSelfDestructUi.Key, args.User);
    }

    private void OnStartMessage(Entity<CMUSelfDestructConsoleComponent> ent, ref CMUSelfDestructStartMessage args)
    {
        Start(ent, args.Actor);
    }

    private void OnUiMessageAttempt(Entity<CMUSelfDestructConsoleComponent> ent, ref BoundUserInterfaceMessageAttempt args)
    {
        if (args.UiKey.Equals(CMUSelfDestructUi.Key) && !Authorized(args.Actor))
            args.Cancel();
    }

    private void RefreshUi(EntityUid console)
    {
        var status = CMUSelfDestructStatus.Ready;
        if (Transform(console).MapUid is { } map)
        {
            foreach (var sequence in _sequences)
            {
                if (!_levels.IsSameZNetwork(map, sequence.Map))
                    continue;
                status = sequence.Detonated ? CMUSelfDestructStatus.Detonated : CMUSelfDestructStatus.CountingDown;
                break;
            }
        }
        _ui.SetUiState(console, CMUSelfDestructUi.Key, new CMUSelfDestructUiState(status));
    }

    private void RefreshConsoles(EntityUid map)
    {
        var consoles = EntityQueryEnumerator<CMUSelfDestructConsoleComponent, TransformComponent>();
        while (consoles.MoveNext(out var uid, out _, out var transform))
        {
            if (_levels.IsSameZNetwork(transform.MapUid, map))
                RefreshUi(uid);
        }
    }

    private void Start(EntityUid console, EntityUid user)
    {
        if (TerminatingOrDeleted(console) || !Authorized(user) || Transform(console).MapUid is not { } map)
            return;
        foreach (var sequence in _sequences)
            if (_levels.IsSameZNetwork(map, sequence.Map))
                return;
        var origins = EntityQueryEnumerator<CMUSelfDestructOriginComponent, TransformComponent>();
        EntityCoordinates? origin = null;
        while (origins.MoveNext(out _, out _, out var transform))
        {
            if (_levels.IsSameZNetwork(transform.MapUid, map)) { origin = transform.Coordinates; break; }
        }
        if (origin == null)
        {
            _popup.PopupEntity(Loc.GetString("cmu-self-destruct-no-origin"), console, user);
            return;
        }
        var sounds = new List<EntityUid>();
        foreach (var level in _levels.GetAllNetworkMaps(map))
        {
            var sound = _audio.PlayPvs(new SoundPathSpecifier("/Audio/CMU14/SelfDestruct/alarm.ogg"), level,
                AudioParams.Default.WithLoop(true));
            _audio.SetMapAudio(sound);
            if (sound is { } stream)
                sounds.Add(stream.Entity);
        }
        _sequences.Add(new Sequence(map, origin.Value, _timing.CurTime, sounds));
        RefreshConsoles(map);
        _popup.PopupEntity(Loc.GetString("cmu-self-destruct-started"), console, user);
    }

    public override void Update(float frameTime)
    {
        foreach (var sequence in _sequences)
        {
            if (sequence.Detonated)
                continue;
            if (TerminatingOrDeleted(sequence.Map))
            {
                StopAudio(sequence);
                sequence.Detonated = true;
                continue;
            }
            var elapsed = _timing.CurTime - sequence.Start;
            if (!sequence.Closed && elapsed >= TimeSpan.FromMinutes(1))
            {
                sequence.Closed = true;
                var doors = EntityQueryEnumerator<CMUSelfDestructPodlockComponent, DoorComponent, TransformComponent>();
                while (doors.MoveNext(out var uid, out var podlock, out var door, out var transform))
                {
                    if (!_levels.IsSameZNetwork(transform.MapUid, sequence.Map)) continue;
                    podlock.Locked = true;
                    _doors.StartClosing(uid, door);
                }
            }
            if (elapsed < TimeSpan.FromMinutes(2)) continue;
            sequence.Detonated = true;
            StopAudio(sequence);
            Detonate(sequence.Map, sequence.Origin);
            RefreshConsoles(sequence.Map);
        }
    }

    internal void Detonate(EntityUid map, EntityCoordinates origin)
    {
        if (origin.IsValid(EntityManager))
        {
            var effect = Spawn("RMCExplosionEffectClusterOB", origin);
            _explosion.TryDoEffect(effect);
        }
        var chain = _collide.SpawnChain();
        foreach (var level in _levels.GetAllNetworkMaps(map))
        foreach (var tile in _areas.CMUGetAreaTiles(level, "AU14AreaStableGarrisonWeyland"))
            _fire.SpawnFire(tile, "CMUTileFireOBAegis", chain, 1, null, null, out _,
                canSpawn: coords => _areas.TryGetArea(coords, out _, out var proto) && proto.ID == "AU14AreaStableGarrisonWeyland");

        var targets = new List<EntityUid>();
        var entities = EntityQueryEnumerator<TransformComponent>();
        while (entities.MoveNext(out var uid, out var transform))
        {
            if (!_levels.IsSameZNetwork(transform.MapUid, map)) continue;
            if (HasComp<XenoComponent>(uid) || HasComp<BiomorphComponent>(uid) ||
                HasComp<BiomorphMimicTransformedComponent>(uid) ||
                (HasComp<HiveMemberComponent>(uid) && !HasComp<MobStateComponent>(uid)) || HasComp<XenoWeedsComponent>(uid) ||
                HasComp<XenoConstructionPlasmaCostComponent>(uid) || HasComp<XenoStructureUpgradeableComponent>(uid) ||
                HasComp<XenoStructureMapTrackedComponent>(uid) || HasComp<DeletedByWeedKillerComponent>(uid) ||
                HasComp<XenoNestComponent>(uid) || HasComp<XenoEggComponent>(uid) || HasComp<HiveCoreComponent>(uid) ||
                HasComp<BiomorphFleshNestComponent>(uid) || HasComp<BiomorphFleshKudzuComponent>(uid))
                targets.Add(uid);
        }
        foreach (var target in targets)
        {
            if (TerminatingOrDeleted(target)) continue;
            var victim = target;
            if (HasComp<BiomorphMimicTransformedComponent>(target))
                victim = _polymorph.Revert((target, null)) ?? target;
            if (HasComp<XenoComponent>(victim) || HasComp<BiomorphComponent>(victim) || HasComp<BiomorphMimicTransformedComponent>(victim))
                _gib.Gib(victim);
            if (!TerminatingOrDeleted(victim))
                QueueDel(victim);
        }
    }

    private void OnRestart(RoundRestartCleanupEvent args)
    {
        foreach (var sequence in _sequences) StopAudio(sequence);
        _sequences.Clear();
    }

    private void StopAudio(Sequence sequence)
    {
        foreach (var audio in sequence.Audio)
            _audio.Stop(audio);
        sequence.Audio.Clear();
    }
}
