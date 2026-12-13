using UnityEngine; // базовая библиотека Unity

// Скрипт камеры от третьего лица: плавно летит позади дрона и не заваливает горизонт при наклонах
public class DroneCameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target; // объект, за которым летит камера (наш дрон)
    [SerializeField] private Vector3 offset = new Vector3(0f, 1.8f, -4.5f); // смещение камеры: на 1.8 м выше и на 4.5 м позади дрона
    [SerializeField] private float smoothSpeed = 10f; // плавность догоняния позиции камеры
    [SerializeField] private float rotationSmooth = 6f; // плавность поворота взгляда камеры

    public void SetTarget(Transform newTarget) // метод, чтобы привязать дрон к камере из скрипта сборки сцены
    {
        target = newTarget; // запоминаю цель
    }

    private void LateUpdate() // вызывается ПОСЛЕ всех движений дрона, чтобы картинка не дёргалась
    {
        if (target == null) return; // если цель не назначена — выхожу

        // проецирую вектор «вперёд» дрона на горизонтальную плоскость, чтобы крен и тангаж дрона не наклоняли камеру
        Vector3 forwardFlat = Vector3.ProjectOnPlane(target.forward, Vector3.up).normalized;
        if (forwardFlat.sqrMagnitude < 0.001f) forwardFlat = Vector3.forward; // защита, если дрон встал ровно вертикально

        Quaternion desiredRotation = Quaternion.LookRotation(forwardFlat, Vector3.up); // строю горизонтальный поворот по курсу дрона
        Vector3 desiredPosition = target.position + desiredRotation * offset; // вычисляю точку позади дрона с учётом его разворота

        // плавно двигаю камеру из текущей позиции в желаемую (линейная интерполяция Lerp)
        transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);

        // точка, куда смотрит камера: на 4 метра перед дроном и чуть выше на 0.5 м (удобно видеть следующую рамку)
        Vector3 lookTarget = target.position + forwardFlat * 4.0f + Vector3.up * 0.5f;
        Quaternion targetLook = Quaternion.LookRotation(lookTarget - transform.position); // нужный поворот камеры в сторону этой точки
        // плавно поворачиваю камеру сферической интерполяцией Slerp
        transform.rotation = Quaternion.Slerp(transform.rotation, targetLook, rotationSmooth * Time.deltaTime);
    }
}
