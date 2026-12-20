using UnityEngine;
using UnityEngine.UI;

public class RaycastUI : MonoBehaviour
{
    public Text hitText;

    private string lastName = "-";

    private void Start()
    {
        hitText.text = "Raycast: " + lastName;
    }

    private void Update()
    {
        int mask = LayerMask.GetMask("RaycastTarget");
        RaycastHit hit;

        if (Physics.Raycast(transform.position, transform.forward, out hit, 100f, mask))
        {
            lastName = hit.collider.gameObject.name;
        }

        hitText.text = "Raycast: " + lastName;
    }
}
