using UnityEngine;

public sealed class AcceleratedProjectileFlight
{
    private Vector3 _position;
    private float _speed;
    private float _acceleration;
    private float _maximumSpeed;

    public void Initialize(Vector3 origin, ProjectileMotionData motion)
    {
        _position = origin;
        _speed = motion.InitialSpeed;
        _acceleration = motion.Acceleration;
        _maximumSpeed = motion.MaximumSpeed;
    }

    public Vector3 Step(Vector3 target, float deltaTime, out bool arrived)
    {
        // Free-flight part of physNProjectile: update velocity, bound it, then move.
        // No physics-volume drag or world collision is simulated by this visual player.
        _speed = Mathf.Min(_speed + _acceleration * deltaTime, _maximumSpeed);
        var displacement = _speed * deltaTime;
        var distance = Vector3.Distance(_position, target);
        arrived = distance <= displacement;
        _position = arrived ? target : Vector3.MoveTowards(_position, target, displacement);
        return _position;
    }
}
