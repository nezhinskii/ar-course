using UnityEngine;

public class ModelTapController : MonoBehaviour
{
    private Animation animation;
    private bool isPlaying;
    private GameObject[] childObjects;

    void Start()
    {
        animation = GetComponent<Animation>();
        isPlaying = false;
        Transform parent = transform.parent;
        childObjects = new GameObject[parent.childCount];
        int index = 0;
        for (int i = 0; i < parent.childCount; i++)
        {
            GameObject child = parent.GetChild(i).gameObject;
            if (child != gameObject)
            {
                childObjects[index] = child;
                child.SetActive(false);
                index++;
            }
        }
    }

    void Update()
    {
        Vector2 contactPosition = Vector2.zero;
        if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
        {
            contactPosition = Input.GetTouch(0).position;
        }

        if (Input.GetMouseButtonDown(0))
        {
            contactPosition = Input.mousePosition;
        }
        if (contactPosition != Vector2.zero)
        {
            Ray ray = Camera.main.ScreenPointToRay(contactPosition);
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit))
            {
                if (hit.collider.gameObject == gameObject)
                {
                    ToggleAnimation();
                }
            }
        }
    }

    private void ToggleAnimation()
    {
        if (!isPlaying)
        {
            animation.Play();
            isPlaying = true;
        }
        else
        {
            animation.Stop();
            isPlaying = false;
        }
        foreach (GameObject child in childObjects)
        {
            if (child != null)
            {
                child.SetActive(isPlaying);
            }
        }
    }
}