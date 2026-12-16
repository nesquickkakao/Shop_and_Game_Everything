using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{

    [Header("Movement")]
    public float moveSpeed;
    public float walkspeed;
    public float sprintspeed;
    public float groundDrag;
    

    [Header("Jumping")]
    public float JumpForce;
    public float JumpCooldown;
    public float airmultiplier;
    bool readytojump;

    [Header("crouching")]
    public float crouchSpeed;
    public float crouchYscale;
    public float startYscale;


    [Header("Key Binds")]
    public KeyCode jumpKey= KeyCode.Space;
    public KeyCode sprintkey=KeyCode.LeftShift;
    public KeyCode crouchKey=KeyCode.LeftControl;

    [Header("Ground Check")]
    public float PlayerHeight;
    public LayerMask WhatIsGround;
    bool Grounded;

    public Transform orientation;

    float HorizontalInput;
    float VerticalInput;

    Vector3 moveDirection;

    Rigidbody rb;

    public MovementState state;
    public enum MovementState
    {
        walking,
        sprinting,
        crouching,
        air
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        rb =GetComponent<Rigidbody>();
        rb.freezeRotation=true;
        readytojump=true;
        
        startYscale=transform.localScale.y;

    }

    // Update is called once per frame
    void Update()
    {
        Grounded=Physics.Raycast(transform.position,Vector3.down,PlayerHeight*0.5f + 0.2F,WhatIsGround);

        Myinput();
        SpeedControl();
        StateHandler();

        if (Grounded)
            rb.linearDamping=groundDrag;
        else
        rb.linearDamping=0;
        
    }

    public void FixedUpdate()
    {
        Moveplayer();
    }

    private void Myinput()
    {
        HorizontalInput=Input.GetAxisRaw("Horizontal");
        VerticalInput=Input.GetAxisRaw("Vertical");

        if (Input.GetKey(jumpKey) && readytojump && Grounded)
        {
            readytojump=false;

            jump();

            Invoke(nameof(ResetJump),JumpCooldown);

        }

        if (Input.GetKeyDown(crouchKey))
        {
            transform.localScale=new Vector3(transform.localScale.x,crouchYscale,transform.localScale.z);
            rb.AddForce(Vector3.down*5f,ForceMode.Impulse);
        }

        if (Input.GetKeyUp(crouchKey))
        {
            transform.localScale=new Vector3(transform.localScale.x,startYscale,transform.localScale.z);
        }
    }

    public void StateHandler()
    {
        if (Input.GetKey(crouchKey))
        {
            state=MovementState.crouching;
            moveSpeed=crouchSpeed;
        }

        if (Grounded && Input.GetKey(sprintkey))
        {
            state=MovementState.sprinting;
            moveSpeed=sprintspeed;
        }

        else if (Grounded)
        {
            state=MovementState.walking;
            moveSpeed=walkspeed;
        }

        else
        {
            state=MovementState.air;
        }
    }

    private void Moveplayer()
    {
        moveDirection=orientation.forward*VerticalInput+orientation.right*HorizontalInput;
        if(Grounded)
           rb.AddForce(moveDirection.normalized*moveSpeed*10f,ForceMode.Force);
        else if(!Grounded)
           rb.AddForce(moveDirection.normalized*moveSpeed*10f*airmultiplier,ForceMode.Force);
    }

    private void SpeedControl()
    {
        Vector3 flatVel=new Vector3(rb.linearVelocity.x,0f,rb.linearVelocity.z);

        if (flatVel.magnitude > moveSpeed)
        {
            Vector3 limitedVel=flatVel.normalized*moveSpeed;
            rb.linearVelocity=new Vector3(limitedVel.x, rb.linearVelocity.y, limitedVel.z);
        }
    }

    private void jump()
    {
        rb.linearVelocity= new Vector3(rb.linearVelocity.x,0f, rb.linearVelocity.z);
        rb.AddForce(transform.up*JumpForce,ForceMode.Impulse);
    }

    private void ResetJump()
    {
        readytojump=true;
    }
}
