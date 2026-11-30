using System.Collections.Generic;
using System.Linq;
using Spine.Unity;
using UnityEngine;

/// <summary>Runs one orthographic room, its actors and its independent report cursor.</summary>
public sealed class BattleLaneView : MonoBehaviour
{
    /// <summary>Orthographic room camera.</summary>
    [SerializeField]
    private Camera laneCamera;

    /// <summary>Scrolling map geometry.</summary>
    [SerializeField]
    private Transform rooms;

    /// <summary>Recovered enemy skeletons.</summary>
    [SerializeField]
    private SkeletonDataAsset[] monsterModels;

    /// <summary>Configuration IDs paired with the skeletons.</summary>
    [SerializeField]
    private int[] monsterIds;

    /// <summary>Unit sprite for world-space health bars.</summary>
    [SerializeField]
    private Sprite barSprite;

    /// <summary>Live enemy formation.</summary>
    private readonly List<SkeletonAnimation> enemies = new List<SkeletonAnimation>();

    /// <summary>Health fills in formation order.</summary>
    private readonly List<Transform> enemyBars = new List<Transform>();

    /// <summary>Active lane hero.</summary>
    private SkeletonAnimation hero;

    /// <summary>Hero health fill.</summary>
    private Transform heroBar;

    /// <summary>Owned camera texture.</summary>
    private RenderTexture target;

    /// <summary>Recorded actions for this lane.</summary>
    private FightAction[] actions;

    /// <summary>Floating damage text.</summary>
    private TextMesh number;

    /// <summary>Next recorded attack.</summary>
    private int cursor;

    /// <summary>Current wave configuration ID.</summary>
    private int wave;

    /// <summary>Time since the previous action.</summary>
    private float clock;

    /// <summary>Remaining attack movement time.</summary>
    private float hitTime;

    /// <summary>Attacker rest position.</summary>
    private Vector3 origin;

    /// <summary>Furthest point of the attack.</summary>
    private Vector3 destination;

    /// <summary>Actor moving for the current hit.</summary>
    private SkeletonAnimation striker;

    /// <summary>Initial room offset.</summary>
    private float roomStart;

    /// <summary>Distance travelled through the room.</summary>
    private float scroll;

    /// <summary>Remaining entrance time.</summary>
    private float enterTime;

    /// <summary>Opening hero health.</summary>
    private int initialHeroHp;

    /// <summary>Whether the lane is settled.</summary>
    private bool finished;

    /// <summary>Resting animation.</summary>
    private const string idle = "idle";

    /// <summary>Travel animation.</summary>
    private const string run = "run";

    /// <summary>Attack animation.</summary>
    private const string attack = "attack";

    /// <summary>Hit reaction animation.</summary>
    private const string hit = "hit";

    /// <summary>Defeat animation.</summary>
    private const string death = "death";

    /// <summary>Reusable skeleton bounds buffer.</summary>
    private float[] vertices;

    /// <summary>Returns the fraction of actions played.</summary>
    /// <returns>The fraction played.</returns>
    public float Progress() { return (float)cursor / actions.Length; }

    /// <summary>Reads the final hero health.</summary>
    /// <returns>Whether the hero survived.</returns>
    public bool Survived() { return actions[actions.Length-1].heroHp > 0; }

    /// <summary>Reports whether playback has ended.</summary>
    /// <returns>Whether playback has finished.</returns>
    public bool IsFinished() { return finished; }

    /// <summary>Connects the camera and initializes combatants.</summary>
    /// <param name="model">Hero skeleton.</param>
    /// <param name="sequence">Lane actions in playback order.</param>
    /// <param name="index">Lane index.</param>
    /// <returns>Camera output for the HUD.</returns>
    public RenderTexture Open(SkeletonDataAsset model, FightAction[] sequence, int index)
    {
        target = new RenderTexture(800, 420, 16);
        target.Create();
        laneCamera.targetTexture = target;
        actions = sequence;
        initialHeroHp = sequence[0].heroHp;
        roomStart = rooms.localPosition.x - index * 2.3f;
        hero = Spawn(model, new Vector3(-2.1f,-1.35f,0), 1.18f, facingRight: true);
        heroBar = Bar(hero.transform.localPosition + Vector3.up * 1.28f, true);
        number = new GameObject("Damage").AddComponent<TextMesh>();
        number.transform.SetParent(transform, false);
        number.characterSize = 0.045f;
        number.fontSize = 64;
        number.anchor = TextAnchor.MiddleCenter;
        number.GetComponent<MeshRenderer>().sortingOrder = 80;
        StartWave(sequence[0].waveId);

        return target;
    }

    /// <summary>Advances movement and recorded attacks.</summary>
    /// <param name="dt">Elapsed playback time.</param>
    public void Tick(float dt)
    {
        if (finished)
            return;
        if (enterTime > 0)
        {
            enterTime = Mathf.Max(0,enterTime-dt);
            scroll += dt * .7f;
            rooms.localPosition = Vector3.right * (roomStart - scroll);
            hero.transform.localPosition = new Vector3(-2.1f-enterTime*1.4f,-1.35f,0);
            heroBar.parent.position = hero.transform.position + Vector3.up*1.28f;
            for (int i=0;i<enemies.Count;i++)
            {
                var point=Position(i)+Vector3.right*enterTime*1.6f;
                enemies[i].transform.localPosition=point;
                var healthRoot=enemyBars[i].parent;
                healthRoot.localPosition=new Vector3(point.x,healthRoot.localPosition.y,0);
                if (enterTime==0) Play(enemies[i],idle,true);
            }
            if (enterTime==0) Play(hero,idle,true);

            return;
        }
        if (hitTime > 0)
        {
            hitTime = Mathf.Max(0,hitTime-dt);
            if (striker)
                striker.transform.localPosition = Vector3.Lerp(origin,destination,Mathf.Sin(hitTime/.44f*Mathf.PI));
            number.transform.localPosition += Vector3.up * dt * .7f;
            if (hitTime==0) number.text = "";
        }
        heroBar.parent.position = hero.transform.position + Vector3.up * 1.28f;
        for (int i=0;i<enemies.Count;i++)
        {
            float height = enemies.Count == 1 ? 1.8f : 1.06f;
            enemyBars[i].parent.position = enemies[i].transform.position + Vector3.up * height;
        }
        clock += dt;
        if (clock < .56f)
            return;
        clock=0;
        if (cursor == actions.Length)
        {
            finished=true;

            return;
        }
        var action=actions[cursor];
        if (wave!=action.waveId)
        {
            StartWave(action.waveId);

            return;
        }
        var enemy=enemies[action.slot];
        striker=action.heroAttacked ? hero : enemy;
        var victim=action.heroAttacked ? enemy : hero;
        origin=striker.transform.localPosition;
        destination=Vector3.Lerp(origin,victim.transform.localPosition,.72f);
        Play(striker,attack,false);
        int hp=action.heroAttacked ? action.enemyHp : action.heroHp;
        Play(victim,hp==0 ? death : hit,false);
        var bar=action.heroAttacked ? enemyBars[action.slot] : heroBar;
        int max=action.heroAttacked ? Config.Excel.fightWaveConfig[wave].Health[action.slot] : initialHeroHp;
        bar.localScale=new Vector3(.94f*hp/max,.64f,1);
        bar.localPosition=new Vector3((bar.localScale.x-.94f)/2,0,0);
        if(hp==0)
        {
            bar.parent.gameObject.SetActive(false);
            if(victim.Skeleton.Data.FindAnimation(death)==null)
                victim.gameObject.SetActive(false);
        }
        number.text="-"+action.damage;
        number.color=action.heroAttacked ? new Color(1,.8f,.3f) : new Color(1,.35f,.24f);
        number.transform.localPosition=victim.transform.localPosition + Vector3.up*1.55f;
        hitTime=.44f;
        cursor++;
    }

    /// <summary>Instantiates and sizes a recovered Spine actor.</summary>
    /// <param name="asset">Original skeleton.</param>
    /// <param name="position">Lane-local position.</param>
    /// <param name="height">Desired world height.</param>
    /// <returns>The created actor.</returns>
    /// <param name="facingRight">Whether the actor faces the enemy side of the lane.</param>
    private SkeletonAnimation Spawn(SkeletonDataAsset asset, Vector3 position, float height, bool facingRight)
    {
        var actor = SkeletonAnimation.NewSkeletonAnimationGameObject(asset);
        actor.transform.SetParent(transform, false);
        actor.transform.localPosition = position;
        actor.Skeleton.GetBounds(out _, out _, out _, out float h, ref vertices);
        actor.transform.localScale = Vector3.one * height / Mathf.Max(0.01f, h);
        actor.Skeleton.ScaleX = facingRight ? 1f : -1f;
        actor.GetComponent<MeshRenderer>().sortingOrder = 30 - Mathf.RoundToInt(position.y * 5);

        return actor;
    }

    /// <summary>Builds a health display above a combatant.</summary>
    /// <param name="position">Lane-local position.</param>
    /// <param name="ally">Whether to use allied colors.</param>
    /// <returns>The fill transform.</returns>
    private Transform Bar(Vector3 position, bool ally)
    {
        var back = new GameObject("HP").AddComponent<SpriteRenderer>();
        back.transform.SetParent(transform, false);
        back.transform.localPosition = position;
        back.sprite = barSprite;
        back.color = new Color(0.12f,0.07f,0.07f);
        back.sortingOrder = 60;
        back.transform.localScale = new Vector3(0.92f,0.105f,1);
        var fill = new GameObject("Fill").AddComponent<SpriteRenderer>();
        fill.transform.SetParent(back.transform,false);
        fill.transform.localScale = new Vector3(.94f,.64f,1);
        fill.sprite = barSprite;
        fill.color = ally ? new Color(.91f,.28f,.56f) : new Color(.88f,.20f,.16f);
        fill.sortingOrder = 61;

        return fill.transform;
    }

    /// <summary>Plays an available animation and queues idle.</summary>
    /// <param name="actor">Spine actor.</param>
    /// <param name="clip">Animation name.</param>
    /// <param name="loop">Whether playback repeats.</param>
    private static void Play(SkeletonAnimation actor, string clip, bool loop)
    {
        if (actor.Skeleton.Data.FindAnimation(clip) != null)
            actor.AnimationState.SetAnimation(0,clip,loop);
        if (!loop && clip != death && actor.Skeleton.Data.FindAnimation(idle) != null)
            actor.AnimationState.AddAnimation(0,idle,true,0);
    }

    /// <summary>Installs the next enemy formation.</summary>
    /// <param name="id">Wave configuration ID.</param>
    private void StartWave(int id)
    {
        foreach (var actor in enemies)
            Destroy(actor.gameObject);
        foreach (var bar in enemyBars)
            Destroy(bar.parent.gameObject);
        enemies.Clear();
        enemyBars.Clear();
        wave = id;
        var definition = Config.Excel.fightWaveConfig[id];
        for (int i = 0; i < definition.Monsters.Count; i++)
        {
            int model = System.Array.IndexOf(monsterIds,definition.Monsters[i]);
            var position = Position(i);
            float height = definition.Monsters.Count == 1 ? 1.65f : 0.91f;
            var actor = Spawn(monsterModels[model],position, height, facingRight: false);
            enemies.Add(actor);
            enemyBars.Add(Bar(position + Vector3.up * (height + .15f), false));
            Play(actor,run,true);
        }
        Play(hero,run,true);
        enterTime = 1.35f;
        clock = 0;
        striker = null;
    }

    /// <summary>Locates an enemy formation slot.</summary>
    /// <param name="slot">Enemy formation slot.</param>
    /// <returns>The requested position.</returns>
    private static Vector3 Position(int slot)
    {
        return new Vector3(1.3f + (slot % 2) * 1.32f + (slot / 2) * .63f,
            -1.04f - (slot / 2) * .69f, 0);
    }

    /// <summary>Releases the camera target even when the report is interrupted.</summary>
    private void OnDestroy()
    {
        if(laneCamera) laneCamera.targetTexture=null;
        if(target)
        {
            target.Release();
            Destroy(target);
        }
    }
}
