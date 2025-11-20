using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class compassscript : MonoBehaviour
{
    public Transform player;          // Usually your XR camera (MainCamera)
    public RectTransform needleUI;    // UI needle image

    void Update()
    {
        if (player == null || needleUI == null)
            return;

        // Get player's rotation around Y axis
        float heading = player.eulerAngles.y;

        // Needle rotation: negative so it points NORTH
        needleUI.localEulerAngles = new Vector3(0, 0, -heading);
    }
}
