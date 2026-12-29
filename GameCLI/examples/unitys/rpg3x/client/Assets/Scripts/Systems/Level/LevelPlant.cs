using System.Linq;
using UnityEngine;

/// <summary>Editable chapter resource. The baked cell identifies it across the expedition.</summary>
public sealed class LevelPlant : MonoBehaviour
{
    /// <summary>Ingredient catalog key, or zero for edible berries.</summary>
    [SerializeField] private int resource;

    /// <summary>Fruit can disappear independently of foliage.</summary>
    [SerializeField] private GameObject fruit;

    /// <summary>Inventory key used by the chapter exporter.</summary>
    public int resourceId
    {
        get
        {
            return resource;
        }
    }

    /// <summary>Use the same names as the kitchen and pharmacy.</summary>
    internal string title
    {
        get
        {
            return resource == 0 ? TownProducts.current.forage.name
                : TownProducts.current.materials.First(item => item.id == resource).name;
        }
    }

    /// <summary>Grid identity in the half-unit chapter raster.</summary>
    public int cell
    {
        get
        {
            return Mathf.FloorToInt(transform.position.x * 2) + Mathf.FloorToInt(transform.position.z * 2) * 256;
        }
    }

    /// <summary>Attach the drop sparkle to the part that disappears when harvested.</summary>
    internal void ShowSpark(Transform template)
    {
        var target = fruit ? fruit : gameObject;
        var bounds = target.GetComponent<Renderer>().bounds;
        var spark = Instantiate(template, target.transform, false);
        spark.position = bounds.center + Vector3.up * (bounds.extents.y + 0.22f);
        spark.localScale = Vector3.one * 1.35f;
        spark.GetComponent<ParticleSystemRenderer>().sortingOrder = 2;
    }

    /// <summary>Keep the bush visible after picking its fruit.</summary>
    internal void Pick()
    {
        if (fruit)
            fruit.SetActive(false);
        else
            gameObject.SetActive(false);

        enabled = false;
    }
}
