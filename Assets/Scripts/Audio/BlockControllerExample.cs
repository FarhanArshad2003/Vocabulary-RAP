using UnityEngine;

/// <summary>
/// EXAMPLE SCRIPT: Demonstrates how to integrate AudioManager with Tetris block controls.
/// This is a reference implementation showing how to call audio events from game logic.
/// 
/// You can use this as a template or integrate these calls into your existing block controller.
/// </summary>
public class BlockControllerExample : MonoBehaviour
{
    [Header("Block Movement Settings")]
    [Tooltip("Movement speed of the block")]
    public float moveSpeed = 5f;
    
    [Tooltip("Rotation speed of the block")]
    public float rotationSpeed = 90f;
    
    private Vector3 _currentPosition;
    private float _currentRotation;
    
    /// <summary>
    /// Rotates the Tetris piece and plays the rotation sound.
    /// </summary>
    public void RotatePiece()
    {
        // Your rotation logic here
        _currentRotation += rotationSpeed;
        transform.rotation = Quaternion.Euler(0, 0, _currentRotation);
        
        // Play rotation sound
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayRotateSound();
        }
    }
    
    /// <summary>
    /// Moves the piece left and plays the move sound.
    /// </summary>
    public void MoveLeft()
    {
        // Your move left logic here
        _currentPosition.x -= moveSpeed * Time.deltaTime;
        transform.position = _currentPosition;
        
        // Play move sound
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayMoveSound();
        }
    }
    
    /// <summary>
    /// Moves the piece right and plays the move sound.
    /// </summary>
    public void MoveRight()
    {
        // Your move right logic here
        _currentPosition.x += moveSpeed * Time.deltaTime;
        transform.position = _currentPosition;
        
        // Play move sound
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayMoveSound();
        }
    }
    
    /// <summary>
    /// Drops the piece and plays the drop sound.
    /// </summary>
    public void DropPiece()
    {
        // Your drop logic here (e.g., instant placement)
        // This would typically be called when the piece can no longer move down
        
        // Play drop/landing sound
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayDropSound();
        }
    }
    
    /// <summary>
    /// Changes the block shape and plays the shape change sound.
    /// </summary>
    public void ChangeBlockShape()
    {
        // Your shape change logic here
        
        // Play shape change sound
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayShapeChangeSound();
        }
    }
    
    /// <summary>
    /// Called when a line is cleared - plays the line clear sound.
    /// </summary>
    public void OnLineCleared()
    {
        // Your line clear logic here
        
        // Play line clear sound
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayLineClearSound();
        }
    }
    
    /// <summary>
    /// Called during line removal animation - plays the animation sound.
    /// </summary>
    public void OnLineRemoveAnimation()
    {
        // Your animation logic here
        
        // Play line remove animation sound
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayLineRemoveAnimationSound();
        }
    }
    
    // Example: Integration with existing Game events
    // If you're using the Tomino Game class, you could subscribe like this:
    /*
    private void Start()
    {
        // Subscribe to game events if using Tomino Game class
        if (game != null)
        {
            game.PieceRotatedEvent += RotatePiece;
            game.PieceMovedEvent += () => {
                // Determine if left or right, then call appropriate method
                AudioManager.Instance.PlayMoveSound();
            };
            game.PieceFinishedFallingEvent += DropPiece;
            game.LinesClearedEvent += (linesCount) => {
                AudioManager.Instance.PlayLineClearSound();
            };
        }
    }
    */
}

