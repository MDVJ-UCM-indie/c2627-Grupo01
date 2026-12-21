using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class CharacterMotor : MonoBehaviour
{
    //  Constants
    //  Since we don't multithread this buffer and we read immediately after writing,
    //  we can reuse it for all CharacterMotors to reduce memory consumption, should multiple motors exist
    private static readonly Collider[] ResultsBuffer = new Collider[4];

    //  Inspector
    [Header("Ground")]
    [SerializeField, Min(0f)] private float _groundRadius = 0.5f;
    [SerializeField, Min(0f)] private float _groundOffset = 0.05f;
    [SerializeField] private LayerMask _groundMask = 1 << 0;

    [Header("Walls")]
    [SerializeField, Min(0f)] private float _wallOffset = 0.05f;
    [SerializeField] private LayerMask _wallMask = 1 << 0;

    //  Fields
    private CharacterController _controller;
    private float _ignoreGroundTimer;
    private float _ignoreWallTimer;

    //  Properties
    public IMotorController Controller { get; set; }
    public bool IsGrounded { get; private set; }
    public bool IsNearWall { get; private set; }
    public Vector3 ToWall { get; private set; }

    //  Methods
    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
        _controller.minMoveDistance = 0f;   //  If the speed is too small, the controller never moves
    }
    private void FixedUpdate()
    {
        IsGrounded = CheckIsGrounded();
        IsNearWall = CheckIsNearWall();
    }
    private void Update()
    {
        if (_ignoreGroundTimer > 0f)
            _ignoreGroundTimer -= Time.deltaTime;
        if (_ignoreWallTimer > 0f)
            _ignoreWallTimer -= Time.deltaTime;

        //  CharacterController does not provide pose interpolation, so we must use Update for this
        Vector3 linearVelocity = _controller.velocity;

        Controller?.UpdateVelocity(ref linearVelocity, Time.deltaTime);

        _controller.Move(linearVelocity * Time.deltaTime);
    }
    private void OnValidate()
    {
        if (_controller != null)
            _wallOffset = Mathf.Min(_wallOffset, _controller.radius);
    }
    private void OnDrawGizmosSelected()
    {
        if (_controller == null && !TryGetComponent(out _controller))
            return;

        Gizmos.color = Color.softGreen;
        Gizmos.DrawWireSphere(CalculateGroundPoint(), _groundRadius);

        Gizmos.color = Color.softRed;
        CalculateWallPoints(
            out Vector3 point0,
            out Vector3 point1,
            out Vector3 point2,
            out Vector3 point3
        );
        Gizmos.DrawWireSphere(point0, _wallOffset);
        Gizmos.DrawWireSphere(point1, _wallOffset);
        Gizmos.DrawLine(point0, point1);
        Gizmos.DrawWireSphere(point2, _wallOffset);
        Gizmos.DrawWireSphere(point3, _wallOffset);
        Gizmos.DrawLine(point2, point3);
    }

    public void DecomposeVelocity(Vector3 linearVelocity, out Vector3 planarVelocity, out Vector3 verticalVelocity)
    {
        //  If "up" can every be changed (can't because CharacterController is "well written" ;) ),
        // modify projection vector here (Vector3.up)
        planarVelocity = Vector3.ProjectOnPlane(linearVelocity, Vector3.up);
        verticalVelocity = Vector3.Project(linearVelocity, Vector3.up);
    }
    public void IgnoreGrounding(float duration = 0.1f)
    {
        _ignoreGroundTimer = duration;
    }
    public void IgnoreWalls(float duration = 0.1f)
    {
        _ignoreWallTimer = duration;
    }

    private Vector3 CalculateGroundPoint()
    {
        float offset =
            Mathf.Max(_controller.height / 2f, _controller.radius)
            - _controller.radius
            + _controller.skinWidth
            + _groundOffset;

        return
            transform.position
            + _controller.center
            + offset * Vector3.down;
    }
    private void CalculateWallPoints(
        out Vector3 lowerLeftCenter,
        out Vector3 upperLeftCenter,
        out Vector3 lowerRightCenter,
        out Vector3 upperRightCenter
    )
    {
        float horizontalOffset =
            _controller.radius
            + _wallOffset;
        float verticalOffset =
            Mathf.Max(_controller.height / 2f, _controller.radius)
            - _controller.radius
            - _wallOffset;

        Vector3 rightOffset = horizontalOffset * transform.right;
        Vector3 centre = transform.position + _controller.center;

        lowerLeftCenter = centre - rightOffset + verticalOffset * Vector3.down;
        upperLeftCenter = centre - rightOffset + verticalOffset * Vector3.up;
        lowerRightCenter = centre + rightOffset + verticalOffset * Vector3.down;
        upperRightCenter = centre + rightOffset + verticalOffset * Vector3.up;
    }
    private bool CheckIsGrounded()
    {
        if (_ignoreGroundTimer > 0f)
            return false;

        int numResults = Physics.OverlapSphereNonAlloc(
            position: CalculateGroundPoint(),
            radius: _groundRadius,
            results: ResultsBuffer,
            layerMask: _groundMask,
            queryTriggerInteraction: QueryTriggerInteraction.Ignore
        );

        for (int i = 0; i < numResults; ++i)
        {
            Collider collider = ResultsBuffer[i];

            if (collider != null && collider != _controller)
                return true;
        }

        return false;
    }
    private bool CheckIsNearWall()
    {
        ToWall = Vector3.zero;

        if (_ignoreWallTimer > 0f)
            return false;

        CalculateWallPoints(
            out Vector3 lowerLeftCenter,
            out Vector3 upperLeftCenter,
            out Vector3 lowerRightCenter,
            out Vector3 upperRightCenter
        );

        if (OverlapWall(lowerLeftCenter, upperLeftCenter))
        {
            ToWall = -transform.right;
            return true;
        }
        else if (OverlapWall(lowerRightCenter, upperRightCenter))
        {
            ToWall = transform.right;
            return true;
        }
        else
            return false;
    }
    private bool OverlapWall(Vector3 lowerCenter, Vector3 upperCenter)
    {
        int numResults = Physics.OverlapCapsuleNonAlloc(
            point0: lowerCenter,
            point1: upperCenter,
            radius: _wallOffset,
            results: ResultsBuffer,
            layerMask: _wallMask,
            queryTriggerInteraction: QueryTriggerInteraction.Ignore
        );

        for (int i = 0; i < numResults; ++i)
        {
            Collider collider = ResultsBuffer[i];

            if (collider != null && collider != _controller)
                return true;
        }

        return false;
    }
}
