using UnityEngine;

[RequireComponent(typeof(Health))]
public class DisableOnDeath : MonoBehaviour
{
    private Health health;

    private void Awake()
    {
        health = GetComponent<Health>();
    }

    private void OnEnable()
    {
        if (health == null)
            health = GetComponent<Health>();

        health.OnDeath.AddListener(DisableObject);
    }

    private void OnDisable()
    {
        if (health != null)
            health.OnDeath.RemoveListener(DisableObject);
    }

    private void DisableObject()
    {
        gameObject.SetActive(false);
    }
}
