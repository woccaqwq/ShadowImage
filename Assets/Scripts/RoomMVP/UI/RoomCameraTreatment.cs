using UnityEngine;

[RequireComponent(typeof(Camera))]
public sealed class RoomCameraTreatment : MonoBehaviour
{
    public Material filter;
    float exposure = 1;
    float blur;

    public void SetMode(RoomFlowController.Mode mode)
    {
        switch (mode)
        {
            case RoomFlowController.Mode.InventoryUI:
            case RoomFlowController.Mode.ClueReaderUI:
            case RoomFlowController.Mode.Pause:
                exposure = .57f;
                blur = 2.2f;
                break;
            case RoomFlowController.Mode.PuzzleWorkbenchUI:
                exposure = .76f;
                blur = 2.2f;
                break;
            default:
                exposure = 1;
                blur = 0;
                break;
        }
    }

    void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (!filter || (exposure == 1 && blur == 0))
        {
            Graphics.Blit(source, destination);
            return;
        }
        filter.SetFloat("_Exposure", exposure);
        filter.SetFloat("_Blur", blur);
        Graphics.Blit(source, destination, filter);
    }
}
