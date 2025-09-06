using UnityEngine;

public class Dirty : MonoBehaviour
{
    [SerializeField] Floor floor; // So that it can access private elems of the floor
    Renderer planeRenderer;

    // As soon as program starts, rgets the floor
    void Awake()
    {
        if (floor != null)
        {
            planeRenderer = floor.GetComponent<Renderer>();
        }
    }

    // Sets dirt using the Python instructions 
    public void SetDirt(int xDirt, int yDirt)
    {
        var floorBoundary = planeRenderer.bounds; // Gets the boundaries to limit enviornment
        int m = Mathf.Max(1, floor.rows); // Gets rows (aka here the z cause Unity is weird ig)
        int n = Mathf.Max(1, floor.cols); // Now this is the col which is the x

        float zCell = floorBoundary.size.z / m; // Height per row z
        float xCell = floorBoundary.size.x / n; // Width per column x

        // Calculates position using the plane 
        float z = floorBoundary.max.z - (xDirt + 0.5f) * zCell; // Goes from top to bottom
        float x = floorBoundary.min.x + (yDirt + 0.5f) * xCell; // Goes from left to right
        
        Vector3 pos = new Vector3(x, floorBoundary.max.y + 0.01f, z); // Calculates the dirt position

        transform.position = pos; // Now moves the obj to the new position
    }

    // Funct to kill dirty spot
    public void DestroyDirt()
    {
        Debug.Log("Dirty is dead");
        Destroy(gameObject); // Dead dirty spot muahahah
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        //Debug.Log("Dirty spot will be created");
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
