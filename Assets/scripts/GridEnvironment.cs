using UnityEngine;

public class GridEnvironment : MonoBehaviour
{
    [SerializeField] private GameObject tilePrefab;
    [SerializeField] private int width = 10;
    [SerializeField] private int height = 10;
    [SerializeField] private float tileSize = 1f;

    private Tile[,] tileMap;

    void Start()
    {
        GenerateEnvironment(width, height);
    }

    public void GenerateEnvironment(int x, int y)
    {
        tileMap = new Tile[x, y];

        for (int i = 0; i < x; i++)
        {
            for (int j = 0; j < y; j++)
            {
                Vector2 position = new Vector2(i * tileSize, j * tileSize);
                GameObject tileObj = Instantiate(tilePrefab, position, Quaternion.identity, transform);
                
                Tile tile = tileObj.GetComponent<Tile>();
                tile.Initialize(new Vector2Int(i, j));

                tileMap[i, j] = tile;
            }
        }
    }

    public Tile GetTile(int x, int y)
    {
        if (x < 0 || y < 0 || x >= tileMap.GetLength(0) || y >= tileMap.GetLength(1))
            return null;

        return tileMap[x, y];
    }
}
