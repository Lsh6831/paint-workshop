using System;
using UnityEngine;
using UnityEngine.UI;

namespace PaintWorkshop
{

    public class ToolCardView : MonoBehaviour
    {
        public Image icon;
        public Text nameText, statsText, buyText, buyQuantity, upgradeText, lockText;
        public Text buyLevel;
        public Image levelFill;
        public Button infoButton;
        public Button buyButton, upgradeButton;
        public GameObject lockOverlay;
    }
}
