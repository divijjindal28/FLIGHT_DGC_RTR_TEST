using UnityEngine;

public sealed class GameObjectToggle : MonoBehaviour
{
  
    public static void ToggleGameObject(GameObject target)
    {
        if (target == null)
        {
            Debug.LogWarning("GameObjectToggle: No target GameObject was assigned.");
            return;
        }

        target.SetActive(!target.activeSelf);
    }
}
