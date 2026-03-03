using System;
using System.Collections.Generic;
using System.Linq;

namespace GasLogisticsSystem.Services
{
    /// <summary>
    /// Service for route optimization calculations
    /// </summary>
    public class RoutingService
    {
        private const double EarthRadiusKm = 6371.0;
        private const double RoadFactor = 1.3; // Factor to convert straight line to road distance

        public class Point
        {
            public int Id { get; set; }
            public double Latitude { get; set; }
            public double Longitude { get; set; }
            public double Volume { get; set; }
            public bool IsUrgent { get; set; }
            public int Priority { get; set; } // Higher priority = more important
        }

        /// <summary>
        /// Calculate distance between two points using Haversine formula
        /// </summary>
        public double CalculateDistance(double lat1, double lon1, double lat2, double lon2)
        {
            var dLat = ToRadians(lat2 - lat1);
            var dLon = ToRadians(lon2 - lon1);

            var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                    Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) *
                    Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

            var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
            return EarthRadiusKm * c * RoadFactor;
        }

        private double ToRadians(double degrees)
        {
            return degrees * Math.PI / 180;
        }

        /// <summary>
        /// Calculate total distance for a sequence of points
        /// </summary>
        public double CalculateTotalDistance(List<Point> points, List<int> order)
        {
            if (points.Count < 2) return 0;

            double total = 0;
            for (int i = 0; i < order.Count - 1; i++)
            {
                var p1 = points.First(p => p.Id == order[i]);
                var p2 = points.First(p => p.Id == order[i + 1]);
                total += CalculateDistance(p1.Latitude, p1.Longitude, p2.Latitude, p2.Longitude);
            }

            // Return to start? Not needed for delivery routes
            return total;
        }

        /// <summary>
        /// Optimize route using Nearest Neighbor algorithm with priority
        /// </summary>
        public List<int> OptimizeRoute(List<Point> points, double? maxVolume = null)
        {
            if (points.Count == 0) return new List<int>();
            if (points.Count == 1) return new List<int> { points[0].Id };

            var unvisited = points.ToList();
            var route = new List<int>();

            // Start with the highest priority point
            Point current = unvisited.OrderByDescending(p => p.Priority)
                                     .ThenBy(p => p.IsUrgent ? 0 : 1)
                                     .First();
            route.Add(current.Id);
            unvisited.Remove(current);

            double currentVolume = current.Volume;

            while (unvisited.Any())
            {
                // Find nearest unvisited point
                Point nearest = null;
                double minDistance = double.MaxValue;

                foreach (var candidate in unvisited)
                {
                    // Check volume constraint
                    if (maxVolume.HasValue && currentVolume + candidate.Volume > maxVolume.Value)
                    {
                        continue; // Skip if would exceed capacity
                    }

                    var distance = CalculateDistance(
                        current.Latitude, current.Longitude,
                        candidate.Latitude, candidate.Longitude);

                    // Adjust distance based on priority (urgent points get "closer")
                    double adjustedDistance = distance;
                    if (candidate.IsUrgent)
                        adjustedDistance *= 0.7; // Urgent points are considered 30% closer
                    if (candidate.Priority > 0)
                        adjustedDistance *= (1.0 - (candidate.Priority * 0.1)); // Priority reduces effective distance

                    if (adjustedDistance < minDistance)
                    {
                        minDistance = adjustedDistance;
                        nearest = candidate;
                    }
                }

                // If no point found due to volume constraint, start new route
                if (nearest == null)
                {
                    break;
                }

                route.Add(nearest.Id);
                currentVolume += nearest.Volume;
                current = nearest;
                unvisited.Remove(nearest);
            }

            return route;
        }

        /// <summary>
        /// 2-opt optimization to improve existing route
        /// </summary>
        public List<int> ImproveRoute(List<Point> points, List<int> initialOrder)
        {
            var bestOrder = new List<int>(initialOrder);
            var improved = true;

            while (improved)
            {
                improved = false;
                for (int i = 1; i < bestOrder.Count - 2; i++)
                {
                    for (int j = i + 1; j < bestOrder.Count - 1; j++)
                    {
                        // Reverse segment between i and j
                        var newOrder = new List<int>(bestOrder);
                        newOrder.Reverse(i, j - i + 1);

                        // Calculate new total distance
                        double newDistance = CalculateTotalDistance(points, newOrder);
                        double currentDistance = CalculateTotalDistance(points, bestOrder);

                        if (newDistance < currentDistance)
                        {
                            bestOrder = newOrder;
                            improved = true;
                        }
                    }
                }
            }

            return bestOrder;
        }
    }
}