using UnityEngine;
using UnityEngine.Rendering;

namespace InkFlip
{
    // The root of the PlanetWorld scene: an open sandbox whose sky is the planet the player coloured.
    //
    // The planet's own mesh is turned inside out and wrapped round the camera as a sky dome, drawn with the planet's
    // live paint texture, so no baking is needed and the sky is exactly what the planet looks like. The scene's
    // lighting is tinted by the planet's colour while the player is here, and put back when they leave.
    public class PlanetWorld : MonoBehaviour
    {
        [Tooltip("Where the player appears.")]
        public Transform spawn;
        [Tooltip("This world's sun. Switched on only while the player is here.")]
        public Light sun;
        [Tooltip("InkFlip/PlanetSky - assigned here so the shader is included in builds.")]
        public Shader skyShader;
        [Tooltip("Radius of the sky dome. Keep it inside the camera's far plane.")]
        public float domeRadius = 400f;

        Transform dome;
        Material skyMaterial;
        Transform follow;

        // lighting to put back when the player leaves
        bool lightingSaved;
        AmbientMode savedAmbientMode;
        Color savedSky, savedEquator, savedGround, savedFlat;
        Light savedSun;
        Color savedSunColor;

        public void Begin(Paintable planet, Color average, Camera view)
        {
            follow = view != null ? view.transform : null;

            // a planet that was finished with the test key may have no measured colour: use a soft blue
            if (average.a < 0.5f) average = new Color(0.55f, 0.65f, 0.95f, 1f);
            Color fill = Color.Lerp(average, Color.white, 0.25f) * 0.9f;
            fill.a = 1f;

            BuildDome(planet, fill);
            SaveLighting();

            RenderSettings.ambientMode = AmbientMode.Flat;
            Color ambient = Color.Lerp(fill, Color.white, 0.4f) * 0.8f;
            ambient.a = 1f;
            RenderSettings.ambientLight = ambient;

            if (sun != null)
            {
                sun.color = Color.Lerp(Color.white, average, 0.25f);
                sun.enabled = true;
                RenderSettings.sun = sun;
            }
        }

        public void End()
        {
            if (sun != null) sun.enabled = false;
            RestoreLighting();
            if (dome != null) Destroy(dome.gameObject);
            if (skyMaterial != null) Destroy(skyMaterial);
            dome = null;
            skyMaterial = null;
        }

        void LateUpdate()
        {
            if (dome != null && follow != null) dome.position = follow.position;
        }

        void OnDestroy()
        {
            if (skyMaterial != null) Destroy(skyMaterial);
            RestoreLighting();
        }

        void BuildDome(Paintable planet, Color fill)
        {
            Shader shader = skyShader != null ? skyShader : Shader.Find("InkFlip/PlanetSky");
            MeshFilter planetMesh = planet != null ? planet.GetComponent<MeshFilter>() : null;
            if (shader == null || planetMesh == null || planetMesh.sharedMesh == null)
            {
                Debug.LogWarning("PlanetWorld: couldn't build the sky dome (missing sky shader or planet mesh).", this);
                return;
            }

            skyMaterial = new Material(shader) { name = "PlanetSky (runtime)" };
            skyMaterial.SetColor("_FillColor", fill);
            bool painted = planet.IsAllocated;
            skyMaterial.SetFloat("_PaintAmount", painted ? 1f : 0f);
            if (painted) skyMaterial.SetTexture("_PaintTex", planet.DisplayTexture);

            var domeObject = new GameObject("PlanetSky");
            domeObject.transform.SetParent(transform, false);
            float diameter = Mathf.Max(0.0001f, planetMesh.sharedMesh.bounds.size.x);
            domeObject.transform.localScale = Vector3.one * (domeRadius * 2f / diameter);
            domeObject.AddComponent<MeshFilter>().sharedMesh = planetMesh.sharedMesh;
            var meshRenderer = domeObject.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = skyMaterial;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            dome = domeObject.transform;
        }

        void SaveLighting()
        {
            if (lightingSaved) return;
            lightingSaved = true;
            savedAmbientMode = RenderSettings.ambientMode;
            savedSky = RenderSettings.ambientSkyColor;
            savedEquator = RenderSettings.ambientEquatorColor;
            savedGround = RenderSettings.ambientGroundColor;
            savedFlat = RenderSettings.ambientLight;
            savedSun = RenderSettings.sun;
            if (sun != null) savedSunColor = sun.color;
        }

        void RestoreLighting()
        {
            if (!lightingSaved) return;
            lightingSaved = false;
            RenderSettings.ambientMode = savedAmbientMode;
            RenderSettings.ambientSkyColor = savedSky;
            RenderSettings.ambientEquatorColor = savedEquator;
            RenderSettings.ambientGroundColor = savedGround;
            RenderSettings.ambientLight = savedFlat;
            RenderSettings.sun = savedSun;
            if (sun != null) sun.color = savedSunColor;
        }
    }
}
