using UnityEngine;

public class Floor : MonoBehaviour
{
    public int rows;
    public int cols;

    public void SetupGrid(int m, int n)
    {
        rows = m;
        cols = n;
        Debug.Log($"Floor grid set to {m}, {n}");
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        //Debug.Log("Have a floor");
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
