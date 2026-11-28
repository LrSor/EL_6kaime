using UnityEngine;
using UnityEngine.UI;

public class Image_Setter : MonoBehaviour
{
    private Image _image;
    [SerializeField] private Sprite[] _images;

    [SerializeField] private LevelScene_TurnController _turnController;

    private void Start()
    {
        _image = GetComponent<Image>();
    }

    public void SetImage()
    {
        _image.sprite = _images[_turnController.CurrentTurnCount - 1];
    }

}
