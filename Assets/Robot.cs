using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class Robot : MonoBehaviour
{
    [SerializeField] Floor floor; // So that it can access private elems of the floor
    Renderer planeRenderer;

    // As soon as program starts, gets the floor 
    void Awake()
    {
        if (floor != null)
        {
            planeRenderer = floor.GetComponent<Renderer>();
        }
    }

    // Now to move the robot along the floor, where i is like the row start at top and move down, j is the left incr to right col
    public void MoveTo(int i, int j)
    {
        var floorBoundary = planeRenderer.bounds; // Gets the boundaries to limit enviornment
        int m = Mathf.Max(1, floor.rows); // Gets rows (aka here the z cause Unity is weird ig)
        int n = Mathf.Max(1, floor.cols); // Now this is the col which is the x

        float zCell = floorBoundary.size.z / m; // Height per row z
        float xCell = floorBoundary.size.x / n; // Width per column x

        // Calculates position using the plane 
        float z = floorBoundary.max.z - (i + 0.5f) * zCell; // Goes from top to bottom
        float x = floorBoundary.min.x + (j + 0.5f) * xCell; // Goes from left to right

        Vector3 pos = new Vector3(x, floorBoundary.max.y + 0.01f, z); // Calculates the robot pos

        transform.position = pos; // Moves the robot
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        //Debug.Log("Robot created");
    }

    // Update is called once per frame
    void Update()
    {

    }
}