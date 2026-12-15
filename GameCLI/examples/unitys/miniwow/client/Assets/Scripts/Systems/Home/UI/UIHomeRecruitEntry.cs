using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Projects original recruitment bubbles over scene entities.</summary>
[Config("Assets/Data/Widgets/Home/UIHomeRecruitEntry.prefab", WidgetLayer.background, cacheWidget: false)]
[DefaultExecutionOrder(58)]
public sealed class UIHomeRecruitEntry : UIWidget<VMHomeRecruitEntry>
{
    /// <summary>Brother, horn and the two original introductory hero bubbles.</summary>
    [SerializeField]
    private RectTransform[] bubbles;

    /// <summary>Configured interaction IDs corresponding to the authored bubbles.</summary>
    [SerializeField]
    private int[] steps;

    /// <summary>Presentation supplied by the scene owner.</summary>
    private HomeRecruitScene scene;

    /// <summary>Current Home state supplied when this overlay opens.</summary>
    private HomeEntity home;

    /// <summary>Current task prerequisites supplied by the Home system.</summary>
    private TaskCollectionEntity tasks;

    /// <summary>Current recruitment rules supplied by the Home system.</summary>
    private RecruitEntity recruit;

    /// <summary>Receives scene projection without hierarchy searches.</summary>
    /// <param name="context">Current recruitment scene.</param>
    public void BindScene(HomeRecruitScene context)
    {
        scene = context;
    }

    /// <summary>Retains live entity inputs for this overlay's world projection.</summary>
    /// <param name="homeEntity">Current Home state and actor identities.</param>
    /// <param name="taskCollection">Current task prerequisites.</param>
    /// <param name="recruitEntity">Current recruitment rules.</param>
    public void BindEntities(HomeEntity homeEntity, TaskCollectionEntity taskCollection, RecruitEntity recruitEntity)
    {
        home = homeEntity;
        tasks = taskCollection;
        recruit = recruitEntity;
    }

    /// <summary>Binds explicit interaction callbacks.</summary>
    /// <returns>Whether bindings succeeded.</returns>
    protected override bool Bind()
    {
        vm.BrotherClick = OnBrother;
        vm.HornClick = OnHorn;
        vm.FirstClick = OnFirst;
        vm.SecondClick = OnSecond;
        foreach (var bubble in bubbles)
            bubble.gameObject.SetActive(false);

        return true;
    }

    /// <summary>Projects available bubbles after camera movement.</summary>
    private void LateUpdate()
    {
        if (!vm || !scene)
            return;

        if (!scene.CanInteract())
        {
            foreach (var bubble in bubbles)
                bubble.gameObject.SetActive(false);

            return;
        }

        var canvas = GetComponentInParent<Canvas>();
        for (int index = 0; index < steps.Length; index++)
        {
            bool visible = home.village.CanShowRecruitWorldEntry(recruit, steps[index], index < 2, tasks, home);

            Vector3 point = scene.GetScreenPoint(index);
            var entry = bubbles[index];
            if (!visible || point.z <= 0)
            {
                entry.gameObject.SetActive(false);

                continue;
            }

            var parent = (RectTransform)entry.parent;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, point,
                canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, out var position);
            entry.anchoredPosition = position;
            entry.gameObject.SetActive(scene.PlaceEntry(entry));
        }
    }

    /// <summary>Opens the brother's original conversation.</summary>
    /// <param name="button">Clicked bubble.</param>
    /// <returns>Whether the explicit click was accepted.</returns>
    private bool OnBrother(Button button)
    {
        return OpenStep(0);
    }

    /// <summary>Opens the paid horn interaction.</summary>
    /// <param name="button">Clicked bubble.</param>
    /// <returns>Whether the explicit click was accepted.</returns>
    private bool OnHorn(Button button)
    {
        return OpenStep(1);
    }

    /// <summary>Opens the first free hero conversation.</summary>
    /// <param name="button">Clicked bubble.</param>
    /// <returns>Whether the explicit click was accepted.</returns>
    private bool OnFirst(Button button)
    {
        return OpenStep(2);
    }

    /// <summary>Opens the second free hero conversation.</summary>
    /// <param name="button">Clicked bubble.</param>
    /// <returns>Whether the explicit click was accepted.</returns>
    private bool OnSecond(Button button)
    {
        return OpenStep(3);
    }

    /// <summary>Dispatches the configured destination without changing business state.</summary>
    /// <param name="index">Authored interaction slot.</param>
    /// <returns>Whether the sender accepted the request, independently of the business result.</returns>
    private bool OpenStep(int index)
    {
        var step = Config.Excel.recruitStepConfig[steps[index]];

        return Send(new ReqHomeRecruit { buildingId = step.BuildingID });
    }
}
