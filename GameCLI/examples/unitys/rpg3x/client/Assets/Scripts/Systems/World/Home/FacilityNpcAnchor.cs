using UnityEngine;

/// <summary>Stores an editor-authored facility interaction point; runtime uses exported configuration.</summary>
[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class FacilityNpcAnchor : MonoBehaviour
{
    /// <summary>Facility row owned by this station.</summary>
    [SerializeField]
    private int facilityId;

    /// <summary>Interaction distance exported with the station.</summary>
    [SerializeField]
    private float interactionRadius = 2.5f;

    /// <summary>Configured facility identity.</summary>
    public int id
    {
        get
        {
            return facilityId;
        }
    }

    /// <summary>Authoring interaction radius.</summary>
    public float radius
    {
        get
        {
            return interactionRadius;
        }
    }

    /// <summary>Initialize or restore the authoring record.</summary>
    /// <param name="id">Facility identity.</param>
    /// <param name="radius">Interaction distance.</param>
    public void Configure(int id, float radius)
    {
        facilityId = id;
        interactionRadius = radius;
    }

    /// <summary>Keep authoring nodes inactive when the scene is loaded for gameplay.</summary>
    private void OnEnable()
    {
        if (Application.isPlaying)
            gameObject.SetActive(false);
    }
}
