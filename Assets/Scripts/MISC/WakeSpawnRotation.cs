using UnityEngine;

public class WakeSpawnRotation : MonoBehaviour
{
    [SerializeField] private Transform ship;
    [SerializeField] private ParticleSystem wakePS;
    [SerializeField] private float angleOffsetDeg = 0f;

    private ParticleSystem.Particle[] buffer = new ParticleSystem.Particle[256];

    private void LateUpdate()
    {
        if (ship == null || wakePS == null) return;

        // Ensure the Particle System itself isn't spinning particles after birth.
        var rotOverLifetime = wakePS.rotationOverLifetime;
        rotOverLifetime.enabled = false;

        int count = wakePS.GetParticles(buffer);
        if (count == 0) return;

        float zDeg = -(ship.eulerAngles.z + angleOffsetDeg);
        float dt = Time.deltaTime;
        bool changed = false;

        for (int i = 0; i < count; i++)
        {
            // Newly spawned particles have remainingLifetime right near startLifetime.
            float age = buffer[i].startLifetime - buffer[i].remainingLifetime;
            if (age <= dt * 1.5f)
            {
                // For 3D rotation on a particle, rotation3D is in degrees.
                buffer[i].rotation3D = new Vector3(0f, 0f, zDeg);
                changed = true;
            }
        }

        if (changed)
        {
            wakePS.SetParticles(buffer, count);
        }
    }
}
