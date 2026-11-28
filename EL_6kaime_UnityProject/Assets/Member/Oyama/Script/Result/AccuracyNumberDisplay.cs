using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class AccuracyNumberDisplay : MonoBehaviour
{
    [Header("数字Sprite（0～9）")]
    [SerializeField] private List<Sprite> numberSprites = new List<Sprite>();

    [Header("2桁表示用Image（左から順番）")]
    [SerializeField] private List<Image> twoDigitImages = new List<Image>();

    [Header("3桁表示用Image（左から順番）")]
    [SerializeField] private List<Image> threeDigitImages = new List<Image>();

    [SerializeField] private List<Image> UIImages = new List<Image>();

    public void SetNumber(int value)
    {
        value = Mathf.Clamp(value, 0, 100);

        // すべて非表示
        SetImagesActive(twoDigitImages, false);
        SetImagesActive(threeDigitImages, false);

        string number = value.ToString();

        // 2桁以下なら2桁用Imageを使用
        if (value < 100)
        {
            int startIndex = twoDigitImages.Count - number.Length;

            for (int i = 0; i < number.Length; i++)
            {
                SetDigit(twoDigitImages[startIndex + i], number[i] - '0');
            }
        }
        // 100なら3桁用Imageを使用
        else
        {
            for (int i = 0; i < number.Length; i++)
            {
                SetDigit(threeDigitImages[i], number[i] - '0');
            }
        }

        foreach(Image image in UIImages)
        {
            image.enabled = true;
        }
    }

    private void SetDigit(Image image, int digit)
    {
        if (image == null) return;

        image.sprite = numberSprites[digit];
        image.enabled = true;
    }

    private void SetImagesActive(List<Image> images, bool active)
    {
        foreach (Image image in images)
        {
            if (image != null)
                image.enabled = active;
        }
    }
}