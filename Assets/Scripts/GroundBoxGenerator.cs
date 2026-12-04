using System.Collections.Generic;
using UnityEngine;

public class GroundBoxGenerator
{
    public class BoxData
    {
        public Vector3 Position;
        public Vector3 Scale;

        public float Left => Position.x - Scale.x / 2f;
        public float Right => Position.x + Scale.x / 2f;
        public float Top => Position.y + Scale.y / 2f;
    }

    private class PitData
    {
        public float Start;
        public float End;
    }

    private readonly List<PitData> pits = new List<PitData>();

    private const float MinBoxWidth = 2f;
    private const float MaxBoxWidth = 3.5f;

    private const float MinBoxHeight = 1f;
    private const float MaxBoxHeight = 3f;

    private const float BoxDepth = 1f;

    private const float PitChance = 0.45f;

    public List<BoxData> Generate(
        BoxWorld world,
        int boxCount,
        float startX,
        float endX,
        float groundTopY,
        float z)
    {
        List<BoxData> boxes = new List<BoxData>();

        pits.Clear();

        if (world == null || boxCount <= 0 || endX <= startX)
            return boxes;

        float slotWidth = (endX - startX) / boxCount;

        // Generate boxes evenly across the course.
        for (int i = 0; i < boxCount; i++)
        {
            float boxWidth = Mathf.Min(
                Random.Range(MinBoxWidth, MaxBoxWidth),
                slotWidth * 0.75f
            );

            float boxHeight = Random.Range(
                MinBoxHeight,
                MaxBoxHeight
            );

            float centerX = startX + slotWidth * (i + 0.5f);

            Vector3 scale = new Vector3(
                boxWidth,
                boxHeight,
                BoxDepth
            );

            // Place the box directly on top of the ground.
            Vector3 position = new Vector3(
                centerX,
                groundTopY + boxHeight / 2f,
                z
            );

            world.CreatePlatform(position, scale);

            boxes.Add(new BoxData
            {
                Position = position,
                Scale = scale
            });
        }

        // Randomly create pits in the spaces between boxes.
        for (int i = 0; i < boxes.Count - 1; i++)
        {
            if (Random.value >= PitChance)
                continue;

            float gapStart = boxes[i].Right;
            float gapEnd = boxes[i + 1].Left;

            float gapWidth = gapEnd - gapStart;

            if (gapWidth < 1f)
                continue;

            // Random pit width, leaving some ground on both sides.
            float pitWidth = gapWidth * Random.Range(0.65f, 0.9f);

            float pitStart = Random.Range(
                gapStart,
                gapEnd - pitWidth
            );

            pits.Add(new PitData
            {
                Start = pitStart,
                End = pitStart + pitWidth
            });
        }

        return boxes;
    }

    public void CreateGroundSegments(
        BoxWorld world,
        List<BoxData> boxes,
        float startX,
        float endX,
        float groundY,
        float groundHeight,
        float groundDepth,
        float z)
    {
        if (world == null || boxes == null || boxes.Count == 0)
            return;

        // Create ground sections while skipping pit locations.
        float currentX = startX;

        foreach (PitData pit in pits)
        {
            CreateGroundSegment(
                world,
                currentX,
                pit.Start,
                groundY,
                groundHeight,
                groundDepth,
                z
            );

            currentX = pit.End;
        }

        // Create the remaining ground after the final pit.
        CreateGroundSegment(
            world,
            currentX,
            endX,
            groundY,
            groundHeight,
            groundDepth,
            z
        );
    }

    private void CreateGroundSegment(
        BoxWorld world,
        float startX,
        float endX,
        float groundY,
        float groundHeight,
        float groundDepth,
        float z)
    {
        float segmentWidth = endX - startX;

        if (segmentWidth <= 0.1f)
            return;

        Vector3 position = new Vector3(
            (startX + endX) / 2f,
            groundY,
            z
        );

        world.CreateGround(
            position,
            segmentWidth,
            groundHeight,
            groundDepth
        );
    }
}