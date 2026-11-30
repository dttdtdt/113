using GameSystem.CardSystem.Card.Entity;
using GameSystem.Utils;
using TMPro;
using UnityEngine;

namespace GameSystem.UISystem.UIBound
{
    public class CardUIBound : MonoBehaviour
    {
        [SerializeField] private UnityEngine.UI.Image cardColor;
        [SerializeField] private TMP_Text labelName;
        [SerializeField] private TMP_Text cost;
        [SerializeField] private UnityEngine.UI.RawImage picture;
        [SerializeField] private TMP_Text cardDescription;
        [SerializeField] private TMP_Text cardClass;
        private CardInstance data;
        private bool subscribed;

        public CardInstance Data
        {
            get => data;
            set
            {
                Unsubscribe();
                data = value;
                Subscribe();
                Refresh();
            }
        }

        private void OnEnable() { Subscribe(); Refresh(); }
        private void OnDisable() => Unsubscribe();
        private void OnDestroy() => Unsubscribe();

        private void Subscribe()
        {
            if (subscribed || data == null || !isActiveAndEnabled) return;
            data.DataChanged += Refresh;
            subscribed = true;
        }

        private void Unsubscribe()
        {
            if (subscribed && data != null) data.DataChanged -= Refresh;
            subscribed = false;
        }

        public void Refresh()
        {
            if (labelName != null) labelName.text = data?.CardName ?? "";
            if (cost != null) cost.text = data != null ? data.Cost.ToString() : "";
            if (cardDescription != null) cardDescription.text = data != null ? StringMontage.Montage(data.Description) : "";
            if (cardClass != null) cardClass.text = data != null ? TypeName(data.CardType) : "";
            if (cardColor != null) cardColor.color = data != null ? CardOccupationToColor.Get(data.Occupation) : Color.gray;
            if (picture != null)
            {
                picture.texture = data?.CardImage;
                picture.enabled = picture.texture != null;
            }
        }

        private static string TypeName(CardSystem.Card.Enum.CardType type) => type switch
        {
            CardSystem.Card.Enum.CardType.Normal => "常规",
            CardSystem.Card.Enum.CardType.Ability => "能力",
            CardSystem.Card.Enum.CardType.Curse => "诅咒",
            _ => type.ToString()
        };
    }
}
