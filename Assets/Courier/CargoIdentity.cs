using UnityEngine;

namespace Courier
{
    // Assigned when the course is built. A clone gets its own instance ID.
    [DisallowMultipleComponent]
    public sealed class CargoIdentity : MonoBehaviour
    {
        public string id, kind;
    }
}
