using UnityEngine;
using Unity.Cinemachine;

namespace SunShift
{
    // Input only. Cinemachine owns all camera position, rotation, damping and blending.
    public sealed class SunShiftCityCamera : MonoBehaviour
    {
        public CinemachineCamera followCamera;
        public CinemachineCamera overviewCamera;
        public float playSize=15;
        public float overviewSize=44;
        public bool overview;
        void Start(){overview=false;Apply();}
        void Update()
        {
            if(!SunShiftControls.GameplayBlocked && SunShiftControls.Down(SunShiftAction.Overview))overview=!overview;
            float wheel=SunShiftControls.GameplayBlocked ? 0 : Input.GetAxis("Mouse ScrollWheel") +
                ((SunShiftControls.Held(SunShiftAction.ZoomIn)?1:0)-(SunShiftControls.Held(SunShiftAction.ZoomOut)?1:0))*Time.deltaTime;
            // The map now reaches far past the authored street, so the overview has to zoom out further.
            if(overview)overviewSize=Mathf.Clamp(overviewSize-wheel*15,25,110);
            else playSize=Mathf.Clamp(playSize-wheel*12,9,24);
            Apply();
        }
        public void Apply()
        {
            if(followCamera==null||overviewCamera==null)return;
            followCamera.Priority=overview?10:20;
            overviewCamera.Priority=overview?20:10;
            followCamera.Lens.OrthographicSize=playSize;
            overviewCamera.Lens.OrthographicSize=overviewSize;
        }
    }
}
