using UnityEngine; // базовая библиотека Unity

// Стабилизатор горизонта дрона (PD-регулятор):
// плавно наклоняет дрон при нажатии W/A/S/D и автоматически возвращает в горизонт, когда клавиши отпущены
[RequireComponent(typeof(Rigidbody))] // обязательно нужен Rigidbody для приложения выравнивающего момента
public class DroneAutoLevel : MonoBehaviour
{
    [Header("Состояние стабилизатора")] // раздел включения/выключения
    [SerializeField] private bool stabilizationEnabled = true; // true = стабилизатор включён, false = акро-режим

    [Header("Настройки PD-регулятора ориентации")] // коэффициенты регулятора
    [Tooltip("Пропорциональный коэффициент возврата к горизонту")] // подсказка для P
    [SerializeField] private float pGain = 24.0f; // P-коэффициент: насколько сильно дрон тянется к нужному углу

    [Tooltip("Демпфирование угловой скорости (гашение паразитных колебаний/тряски)")] // подсказка для D
    [SerializeField] private float dGain = 7.0f; // D-коэффициент: тормозит вращение, чтобы дрон не раскачивался как маятник

    [Tooltip("Максимальный угол наклона при полете (в градусах)")] // подсказка для макс. наклона
    [SerializeField] private float maxTiltAngle = 16.0f; // предельный угол наклона при зажатых W/A/S/D (в градусах)

    [Tooltip("Скорость изменения угла наклона (плавность ввода)")] // подсказка для плавности
    [SerializeField] private float tiltChangeSpeed = 50.0f; // как быстро меняется целевой угол (градусов в секунду)

    [Header("Ссылки")] // ссылка на скрипт ручного ввода
    [SerializeField] private DroneManualAttitude manualAttitude; // отсюда беру PitchInput и RollInput

    private Rigidbody rb; // физическое тело дрона
    private float targetPitch = 0f; // желаемый угол тангажа от клавиатуры
    private float targetRoll = 0f; // желаемый угол крена от клавиатуры
    private float currentPitch = 0f; // сглаженный текущий целевой тангаж (чтобы не было рывков)
    private float currentRoll = 0f; // сглаженный текущий целевой крен

    public bool IsStabilizationEnabled => stabilizationEnabled; // публичное свойство: включён ли стабилизатор (для HUD и управления)

    public float CurrentTiltAngle => Vector3.Angle(transform.up, Vector3.up); // текущий угол наклона дрона от вертикали в градусах (для HUD)

    private void Awake() // выполняется при запуске сцены
    {
        rb = GetComponent<Rigidbody>(); // получаю Rigidbody дрона
        if (manualAttitude == null) manualAttitude = GetComponent<DroneManualAttitude>(); // нахожу скрипт управления, если не задан
    }

    public void ToggleStabilization() // переключение стабилизатора по кнопке H
    {
        stabilizationEnabled = !stabilizationEnabled; // меняю true на false и наоборот
        // пишу в консоль Unity, какой режим сейчас включён
        Debug.Log($"[Дрон] Стабилизатор: {(stabilizationEnabled ? "<color=green>ВКЛ (AutoLevel)</color>" : "<color=red>ВЫКЛ (Acro mode)</color>")}");
    }

    public void SetStabilization(bool state) // метод, чтобы при необходимости задать состояние напрямую из кода
    {
        stabilizationEnabled = state; // устанавливаю переданное состояние
    }

    private void Update() // каждый кадр обновляю целевые углы наклона
    {
        if (manualAttitude != null) // если скрипт ввода найден
        {
            // умножаю ввод (-1..+1) на максимальный угол:
            // если клавиши не нажаты, ввод = 0, значит целевой угол = 0 (возврат в горизонт)
            targetPitch = manualAttitude.PitchInput * maxTiltAngle; // целевой наклон вперёд/назад
            targetRoll = manualAttitude.RollInput * maxTiltAngle; // целевой крен влево/вправо
        }
        else // если скрипта ввода нет — всегда держу строго горизонт
        {
            targetPitch = 0f; // ноль по тангажу
            targetRoll = 0f; // ноль по крену
        }

        // плавно двигаю currentPitch и currentRoll к целевым углам, чтобы при нажатии клавиш не было резкого удара и тряски
        currentPitch = Mathf.MoveTowards(currentPitch, targetPitch, tiltChangeSpeed * Time.deltaTime);
        currentRoll = Mathf.MoveTowards(currentRoll, targetRoll, tiltChangeSpeed * Time.deltaTime);
    }

    private void FixedUpdate() // физический цикл — считаю и прикладываю стабилизирующий крутящий момент
    {
        if (!stabilizationEnabled || rb == null) return; // если стабилизатор выключен или нет физики — выхожу

        // беру текущий угол поворота дрона вокруг вертикали (курс / Yaw), чтобы стабилизатор не мешал поворачивать на Q/E
        float currentYaw = transform.eulerAngles.y;
        Quaternion horizontalYaw = Quaternion.Euler(0f, currentYaw, 0f); // поворот только по курсу в горизонтальной плоскости

        // собираю желаемую ориентацию дрона: текущий курс + плавный наклон по X (тангаж) и по Z (крен с минусом для правой руки)
        Quaternion desiredAttitude = horizontalYaw * Quaternion.Euler(currentPitch, 0f, -currentRoll);
        Vector3 desiredUp = desiredAttitude * Vector3.up; // получаю вектор, куда ДОЛЖЕН смотреть верх дрона

        Vector3 currentUp = transform.up; // куда СЕЙЧАС смотрит верх дрона
        // векторное произведение даёт ось поворота от currentUp к desiredUp, а его длина = sin(угла ошибки)
        Vector3 errorAxis = Vector3.Cross(currentUp, desiredUp);

        Vector3 currentAngularVel = rb.angularVelocity; // полная текущая угловая скорость дрона
        // вычитаю вращение вокруг оси самого дрона (рыскание), оставляя только скорость наклона (тангаж + крен)
        Vector3 tiltAngularVel = currentAngularVel - Vector3.Project(currentAngularVel, transform.up);

        // главная формула PD-регулятора: P тянет к цели, D тормозит вращение, гася колебания
        Vector3 correctionTorque = errorAxis * pGain - tiltAngularVel * dGain;

        // прикладываю выравнивающий крутящий момент в режиме Acceleration (не зависит от массы и тензора инерции)
        rb.AddTorque(correctionTorque, ForceMode.Acceleration);
    }
}
