using System;
using TMPro;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    public float forceMultiplier;
    public float brakeMultiplier;
    public float maxSpeedForward;
    public float maxSpeedBackward;
    public float turnMultiplier;
    public float gripFactor;
    public float turnFriction;

    public TextMeshProUGUI neutralText;
    public TextMeshProUGUI driveText;
    public TextMeshProUGUI reverseText;
    public TextMeshProUGUI speedText;
    public TextMeshProUGUI brakeText;

    public AudioClip accelerateSound;
    public AudioClip hitSound;
    public AudioClip idleSound;
    public AudioClip reverseSound;
    public AudioClip shiftGearSound;
    public AudioClip reverseFailSound;
    public AudioClip gearShiftFailSound;

    //0 = neutral, 1 = drive, -1 = reverse 
    private Rigidbody _rb;
    private int _gearType;
    private AudioSource _playerAudio;
    private AudioClip _driveSound;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private void Start()
    {
        neutralText.color = Color.red;
        driveText.color = Color.white;
        reverseText.color = Color.white;

        _gearType = 0;

        _rb = GetComponent<Rigidbody>();
        _rb.centerOfMass = new Vector3(0f, -0.9f, 0f);
        _playerAudio = GetComponent<AudioSource>();

        _playerAudio.clip = idleSound;
        _playerAudio.loop = true;
        _playerAudio.Play();
    }

    private void FixedUpdate()
    {
        if (Input.GetKey(KeyCode.B))
        {
            brakeText.color = Color.red;
            if (_rb.linearVelocity.magnitude > 1f)
            {
                var direction = -_rb.linearVelocity.normalized;
                _rb.AddForce(direction * (brakeMultiplier));
                Debug.Log("Braking");
            }
            else
            {
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
            }
        }
        else
        {
            brakeText.color = Color.white;
            if (Input.GetKey(KeyCode.Space))
            {
                ApplyGas();
            }
        }
        
        if (_rb.linearVelocity.magnitude > 0.1f)
        {
            if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.RightArrow))
            {
                if (Input.GetKey(KeyCode.LeftArrow))
                {
                    var turnRate = CalculateTurnSpeed();
                    transform.Rotate(new Vector3(0, -1, 0) * (Time.deltaTime * turnRate), Space.Self);
                }

                if (Input.GetKey(KeyCode.RightArrow))
                {
                    var turnRate = CalculateTurnSpeed();
                    transform.Rotate(new Vector3(0, 1, 0) * (Time.deltaTime * turnRate), Space.Self);
                }

                _rb.linearVelocity *= Mathf.Pow(turnFriction, Time.deltaTime);
            }
        }
    }

    // Update is called once per frame
    private void Update()
    {
        speedText.text = "SPEED: " + Mathf.FloorToInt(_rb.linearVelocity.magnitude * 2.237f) + "mp/h";
        if (Input.GetKeyDown(KeyCode.LeftShift))
        {
            ShiftGear();
        }
        
        if (Input.GetKey(KeyCode.B))
        {
            brakeText.color = Color.red;
        }
        else
        {
            brakeText.color = Color.white;
        }

        if (_gearType != 0)
        {
            if (Input.GetKeyDown(KeyCode.Space))
            {
                if (_gearType == 1)
                {
                    _playerAudio.clip = accelerateSound;
                }
                else if (_gearType == -1)
                {
                    _playerAudio.clip = reverseSound;
                }

                _playerAudio.loop = true;
                _playerAudio.Play();
            }

            if (Input.GetKeyUp(KeyCode.Space))
            {
                _playerAudio.clip = idleSound;
                _playerAudio.loop = true;
                _playerAudio.Play();
            }
        }
        
        AccountForGrip();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.relativeVelocity.magnitude > 1f)
        {
            _playerAudio.PlayOneShot(hitSound);
        }
    }

    private void ShiftGear()
    {
        if (Input.GetKey(KeyCode.B))
        {
            _playerAudio.PlayOneShot(shiftGearSound);
            if (_gearType == 0) //Neutral to Drive
            {
                _gearType = 1;
                neutralText.color = Color.white;
                driveText.color = Color.red;
                reverseText.color = Color.white;
            }
            else if (_gearType == 1) //Drive to Reverse
            {
                if (_rb.linearVelocity.magnitude < 1f)
                {
                    _gearType = -1;
                    neutralText.color = Color.white;
                    driveText.color = Color.white;
                    reverseText.color = Color.red;
                }
                else
                {
                    _playerAudio.PlayOneShot(reverseFailSound);
                }
            }
            else if (_gearType == -1) //Reverse to Neutral
            {
                _gearType = 0;
                neutralText.color = Color.red;
                driveText.color = Color.white;
                reverseText.color = Color.white;
            }
        }
        else
        {
            _playerAudio.PlayOneShot(gearShiftFailSound);
        }
    }

    private void ApplyGas()
    {
        if (_gearType == 1)
        {
            if (_rb.linearVelocity.magnitude < maxSpeedForward)
            {
                var direction = _rb.transform.forward;
                _rb.AddForce(direction * (forceMultiplier));
                Debug.Log("Accelerating");
            }
        }

        if (_gearType == -1)
        {
            if (_rb.linearVelocity.magnitude < maxSpeedBackward)
            {
                var direction = -_rb.transform.forward;
                _rb.AddForce(direction * (forceMultiplier) / 3);
                Debug.Log("Deceleration");
            }
        }
    }

    private void AccountForGrip()
    {
        var slidingSpeed = Vector3.Dot(_rb.linearVelocity, transform.right);
        var slideVector = transform.right * slidingSpeed;
        _rb.linearVelocity -= slideVector * gripFactor;
    }

    private float CalculateTurnSpeed()
    {
        var currSpeed = _rb.linearVelocity.magnitude;
        var speedRatio = currSpeed / maxSpeedForward;
        var rampUp = Mathf.Clamp01(currSpeed / 5f);
        var speedDamping = Mathf.Lerp(1f, 0.3f, speedRatio);
        return rampUp * speedDamping * turnMultiplier;
    }
}