using UnityEngine;

public class CameraSeguir2D : MonoBehaviour
{
    public Transform alvo;
    public Vector3 offset = new Vector3(0f, 0f, -10f);
    public float suavidade = 8f;

    [Header("Travar altura (Y)")]
    public bool travarY = true;
    public float alturaFixaY = 0f;

    [Header("Limites horizontais (X)")]
    public bool usarLimitesX = true;
    public float limiteMinX = -10f;
    public float limiteMaxX = 10f;

    private Camera cam;

    void Awake()
    {
        cam = GetComponent<Camera>();
        if (cam == null)
        {
            cam = Camera.main;
        }
    }

    void LateUpdate()
    {
        if (alvo == null) return;

        float posX = alvo.position.x + offset.x;

        if (usarLimitesX && cam != null)
        {
            float halfHeight = cam.orthographicSize;
            float halfWidth = halfHeight * cam.aspect;

            float minXPermitido = limiteMinX + halfWidth;
            float maxXPermitido = limiteMaxX - halfWidth;

            if (minXPermitido <= maxXPermitido)
            {
                posX = Mathf.Clamp(posX, minXPermitido, maxXPermitido);
            }
            else
            {
                posX = (limiteMinX + limiteMaxX) * 0.5f;
            }
        }

        float posY = travarY ? alturaFixaY : alvo.position.y + offset.y;
        Vector3 posicaoDesejada = new Vector3(posX, posY, offset.z);

        transform.position = Vector3.Lerp(transform.position, posicaoDesejada, suavidade * Time.deltaTime);
    }
}