using UnityEngine;

/// <summary>Original serialized presentation settings without battle callbacks.</summary>
public sealed class LegacyEffectTransform : MonoBehaviour
{
    /// <summary>Authored delay value.</summary>
    public float delay = 0f;

    /// <summary>Authored life value.</summary>
    public float life = 0f;

    /// <summary>Authored transformType value.</summary>
    public int transformType = 0;

    /// <summary>Authored moveSpeed value.</summary>
    public Vector3 moveSpeed = Vector3.zero;

    /// <summary>Authored rotateSpeed value.</summary>
    public Vector3 rotateSpeed = Vector3.zero;

    /// <summary>Authored scaleSpeed value.</summary>
    public Vector3 scaleSpeed = Vector3.zero;

    /// <summary>Authored sinRange value.</summary>
    public Vector3 sinRange = Vector3.zero;

    /// <summary>Authored sinFrequency value.</summary>
    public float sinFrequency = 5f;

    /// <summary>Authored randomRange value.</summary>
    public Vector3 randomRange = Vector3.zero;

    /// <summary>Authored randomFrequency value.</summary>
    public float randomFrequency = 1f;

    /// <summary>Local visual random sampling timer.</summary>
    private float randomTimer;

    /// <summary>Schedule visual activation and removal.</summary>
    private void Start()
    {
        randomTimer = randomFrequency > 0f ? 1f / randomFrequency : 0f;
        if (delay > 0f)
        {
            gameObject.SetActive(false);
            Invoke(nameof(Activate), delay);
        }
        if (life > 0f)
            Destroy(gameObject, life);
    }

    /// <summary>Advance authored transform-only effects.</summary>
    private void Update()
    {
        if (transformType == 0)
        {
            if (moveSpeed != Vector3.zero)
                transform.Translate(moveSpeed * Time.deltaTime, Space.Self);
            else
            {
                transform.Rotate(rotateSpeed * Time.deltaTime, Space.Self);
                transform.localScale += scaleSpeed;
            }
        }
        else if (transformType == 1)
            transform.localPosition = sinRange * Mathf.Sin(Time.time * sinFrequency);
        else if (transformType == 2)
        {
            randomTimer -= Time.deltaTime;
            if (randomTimer <= 0f && randomFrequency > 0f)
            {
                transform.localPosition = new Vector3(Random.Range(-randomRange.x, randomRange.x),
                    Random.Range(-randomRange.y, randomRange.y), Random.Range(-randomRange.z, randomRange.z));
                randomTimer = 1f / randomFrequency;
            }
        }
    }

    /// <summary>Activate the delayed visual.</summary>
    private void Activate()
    {
        gameObject.SetActive(true);
    }
}
