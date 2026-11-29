using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlayerView : MonoBehaviour
{
    private static readonly int Idle = Animator.StringToHash("Base Layer.Idle");
    private static readonly int Run = Animator.StringToHash("Base Layer.Run");

    [SerializeField, Min(0.01f)]
    private float moveSpeed = 4.6f;
    [SerializeField]
    private Animator animator;

    private Vector3 target;
    private bool moving;

    private void Awake()
    {
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        if (animator != null)
        {
            animator.applyRootMotion = false;
        }
    }

    public void SetTarget(Vector3 position, bool instant)
    {
        target = position;
        if (instant)
        {
            transform.position = target;
            transform.localRotation = Quaternion.identity;
            SetMoving(false);
            return;
        }
        
        Vector3 direction = target - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.LookRotation(direction);
        }
        
        SetMoving(transform.position != target);
    }

    private void SetMoving(bool value)
    {
        if (moving == value)
        {
            return;
        }
        
        moving = value;
        if (animator != null)
        {
            animator.CrossFadeInFixedTime(moving ? Run : Idle, 0.09f);
        }
    }

    void Update()
    {
        if (!moving)
        {
            return;
        } 
        
        transform.position = Vector3.MoveTowards(transform.position, target, moveSpeed * Time.deltaTime);
        if (transform.position == target)
        {
            SetMoving(false);
        }
    }
}
