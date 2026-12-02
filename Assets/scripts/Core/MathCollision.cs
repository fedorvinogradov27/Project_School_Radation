using UnityEngine;

namespace RadiationSim.Core
{
    public static class MathCollision
    {
        /// <summary>
        /// Пересечение отрезка и сферы.
        /// </summary>
        public static bool IntersectSphere(Vector3 start, Vector3 end, Vector3 center, float radius, out Vector3 hitPoint, out Vector3 normal)
        {
            // Инициализируем out-параметры, чтобы компилятор не ругался
            hitPoint = Vector3.zero;
            normal = Vector3.zero;

            Vector3 d = end - start;
            Vector3 m = start - center;
            float a = Vector3.Dot(d, d);
            float b = 2f * Vector3.Dot(m, d);
            float c = Vector3.Dot(m, m) - radius * radius;

            // Если старт внутри сферы
            if (c < 0f)
            {
                hitPoint = start;
                normal = (start - center).normalized;
                return true;
            }
            if (a < 1e-6f) return false; // Нет движения и снаружи

            float discriminant = b * b - 4f * a * c;
            if (discriminant < 0f) return false;

            float t = (-b - Mathf.Sqrt(discriminant)) / (2f * a);
            if (t >= 0f && t <= 1f)
            {
                hitPoint = start + d * t;
                normal = (hitPoint - center).normalized;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Пересечение отрезка и OBB (повернутого параллелепипеда).
        /// Возвращает точку входа и нормаль грани.
        /// </summary>
        public static bool IntersectOBB(Vector3 start, Vector3 end, Vector3 center, Vector3 halfExtents, Quaternion rotation, out Vector3 hitPoint, out Vector3 normal)
        {
            // Инициализируем out-параметры
            hitPoint = Vector3.zero;
            normal = Vector3.zero;

            // Переводим отрезок в локальное пространство OBB
            Quaternion invRot = Quaternion.Inverse(rotation);
            Vector3 localStart = invRot * (start - center);
            Vector3 localEnd = invRot * (end - center);
            Vector3 localDir = localEnd - localStart;

            float tmin = 0f;
            float tmax = 1f;
            Vector3 localNormal = Vector3.zero;

            // Метод слэбов (Slab method) для AABB в локальном пространстве
            for (int i = 0; i < 3; i++)
            {
                float halfExt = i == 0 ? halfExtents.x : (i == 1 ? halfExtents.y : halfExtents.z);
                float s = i == 0 ? localStart.x : (i == 1 ? localStart.y : localStart.z);
                float d = i == 0 ? localDir.x : (i == 1 ? localDir.y : localDir.z);

                if (Mathf.Abs(d) < 1e-6f)
                {
                    if (s < -halfExt || s > halfExt) return false; // Параллельно и снаружи
                }
                else
                {
                    float invD = 1f / d;
                    float t1 = (-halfExt - s) * invD;
                    float t2 = (halfExt - s) * invD;
                    if (t1 > t2) { float tmp = t1; t1 = t2; t2 = tmp; }

                    if (t1 > tmin)
                    {
                        tmin = t1;
                        localNormal = Vector3.zero;
                        localNormal[i] = (d < 0f) ? 1f : -1f; // Нормаль смотрит наружу
                    }
                    tmax = Mathf.Min(tmax, t2);
                    if (tmin > tmax) return false;
                }
            }

            // Если старт внутри OBB
            if (tmin == 0f && localNormal == Vector3.zero)
            {
                float minDist = float.MaxValue;
                int bestAxis = 0;
                float bestSign = 1f;
                for (int i = 0; i < 3; i++)
                {
                    float halfExt = i == 0 ? halfExtents.x : (i == 1 ? halfExtents.y : halfExtents.z);
                    float s = i == 0 ? localStart.x : (i == 1 ? localStart.y : localStart.z);
                    float distToFace = halfExt - Mathf.Abs(s);
                    if (distToFace < minDist)
                    {
                        minDist = distToFace;
                        bestAxis = i;
                        bestSign = Mathf.Sign(s);
                    }
                }
                localNormal = Vector3.zero;
                localNormal[bestAxis] = bestSign;
                hitPoint = start;
                normal = rotation * localNormal;
                return true;
            }

            hitPoint = start + (end - start) * tmin;
            normal = rotation * localNormal;
            return true;
        }
    }
}