using UnityEngine;
using UnityEngine.EventSystems;

namespace Gloomdelve
{
    /// <summary>
    /// Shows its 'mark' (a chevron at the left end of a menu row) only while the row it sits on is the selected one
    /// - and gives it a little bob, so the eye finds it.
    /// </summary>
    public class SelectedMark : MonoBehaviour
    {
        public GameObject mark;
        Vector3 home;
        bool homeSet;

        void LateUpdate()
        {
            if (mark == null) return;
            var es = EventSystem.current;
            bool on = es != null && es.currentSelectedGameObject == gameObject;
            if (mark.activeSelf != on) mark.SetActive(on);
            if (!on) return;
            if (!homeSet) { home = mark.transform.localPosition; homeSet = true; }
            mark.transform.localPosition = home + new Vector3(Mathf.Sin(Time.unscaledTime * 6f) * 2.5f, 0f, 0f);
        }
    }
}
