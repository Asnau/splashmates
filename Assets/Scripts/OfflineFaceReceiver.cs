using UnityEngine;

public sealed class OfflineFaceReceiver : MonoBehaviour
{
    public OfflineFacePrototypeUI Owner;
    public void OnOfflineFaceEvent(string json) { if (Owner != null) Owner.Receive(json); }
}
