using UnityEngine;

[DefaultExecutionOrder(-10000)]
public sealed class PlayerBoundaryPhysics : MonoBehaviour
{
    public const string LayerName = "PlayerBoundary";
    private int boundaryLayer = -1;
    private bool[] previous;
    public static int QueryMask
    {
        get
        {
            int layer = LayerMask.NameToLayer(LayerName);
            return layer < 0 ? ~0 : ~(1 << layer);
        }
    }
    private void Awake()
    {
        boundaryLayer = LayerMask.NameToLayer(LayerName);
        int playerLayer = LayerMask.NameToLayer("Player");
        if (boundaryLayer < 0 || playerLayer < 0)
        {
            Debug.LogError("As layers Player e PlayerBoundary precisam existir.", this);
            return;
        }
        previous = new bool[32];
        for (int i = 0; i < 32; i++)
        {
            previous[i] = Physics.GetIgnoreLayerCollision(boundaryLayer, i);
            Physics.IgnoreLayerCollision(boundaryLayer, i, i != playerLayer);
        }
    }
    private void OnDestroy()
    {
        if (previous == null || boundaryLayer < 0) return;
        for (int i = 0; i < 32; i++)
            Physics.IgnoreLayerCollision(boundaryLayer, i, previous[i]);
    }
}
