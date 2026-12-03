using System.Collections.Generic;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.Player;
using UnityEngine;

namespace EscapeUNIFRANZ.Hazards
{
    public enum SecondaryEnemyKind { Dron = 0, Limpiador = 1, Altavoz = 2, Profe = 3 }

    /// <summary>
    /// Villano secundario autónomo. No depende de la escena: lo crea SecondaryEnemyDirector.
    /// Dron: vuela en órbita y persigue si te ve. Limpiador: patrulla y persigue el ruido; las
    /// rocas y muros lo bloquean. Altavoz: estático, llama a los demás si te quedas cerca.
    /// Profesor: avanza hacia ti salvo que lo ilumines con la linterna.
    /// </summary>
    public sealed class SecondaryEnemy2D : MonoBehaviour
    {
        private enum State { Patrol, Chase, Search }

        private static readonly List<SecondaryEnemy2D> All = new List<SecondaryEnemy2D>();

        private SecondaryEnemyKind kind;
        private Sprite[] frames;
        private SpriteRenderer render;
        private Rigidbody2D body;
        private Vector2 home;
        private State state = State.Patrol;
        private Vector2 lastSeen;
        private float lastSeenTime;
        private float searchUntil;
        private float quietUntil;
        private float angle;
        private int waypoint;
        private float exposure;
        private float nextScream;
        private float nextAlertMessage;
        private float animTime;
        private bool moving;
        private bool styled;
        private float nextBind;

        private PlayerVisionController vision;
        private PlayerVisualController visual;
        private GameFlowController flow;
        private GameSessionController session;

        public static string FaceKey(SecondaryEnemyKind k)
        {
            switch (k)
            {
                case SecondaryEnemyKind.Dron: return "dron";
                case SecondaryEnemyKind.Limpiador: return "limpiador";
                case SecondaryEnemyKind.Altavoz: return "altavoz";
                default: return "profe";
            }
        }

        public void Setup(SecondaryEnemyKind enemyKind, Sprite[] kindFrames, Vector2 position)
        {
            kind = enemyKind;
            frames = kindFrames;
            home = position;
            transform.position = position;
            transform.localScale = Vector3.one * 0.75f;
            angle = Random.value * 6.28f;

            render = gameObject.AddComponent<SpriteRenderer>();
            render.sprite = frames != null && frames.Length > 0 ? frames[0] : null;

            // Dron y Altavoz no se mueven por el suelo: el dron vuela y el altavoz es fijo.
            if (kind == SecondaryEnemyKind.Limpiador || kind == SecondaryEnemyKind.Profe)
            {
                body = gameObject.AddComponent<Rigidbody2D>();
                body.gravityScale = 0f;
                body.freezeRotation = true;
                body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                var circle = gameObject.AddComponent<CircleCollider2D>();
                circle.radius = 0.22f;
                circle.offset = new Vector2(0f, 0.2f);
            }
            else if (kind == SecondaryEnemyKind.Altavoz)
            {
                var box = gameObject.AddComponent<BoxCollider2D>();
                box.size = new Vector2(0.4f, 0.5f);
                box.offset = new Vector2(0f, 0.25f);
            }
        }

        private void OnEnable() { All.Add(this); }
        private void OnDisable() { All.Remove(this); }

        /// <summary>Llamada de ayuda: otro enemigo avisa de una posición.</summary>
        public void Alert(Vector2 point, float seconds)
        {
            if (kind != SecondaryEnemyKind.Limpiador && kind != SecondaryEnemyKind.Dron) return;
            if (state == State.Chase) return;
            state = State.Search;
            lastSeen = point;
            searchUntil = Time.time + seconds;
        }

        private bool Bind()
        {
            if (Time.time < nextBind && vision != null && flow != null && session != null) return true;
            nextBind = Time.time + 1f;
            if (vision == null) vision = Object.FindFirstObjectByType<PlayerVisionController>();
            if (flow == null) flow = Object.FindFirstObjectByType<GameFlowController>();
            if (session == null) session = Object.FindFirstObjectByType<GameSessionController>();
            if (vision == null || flow == null || session == null) return false;
            if (visual == null) visual = vision.GetComponent<PlayerVisualController>();
            if (!styled) CopyPlayerLook();
            return true;
        }

        private void CopyPlayerLook()
        {
            var playerSprite = vision.GetComponentInChildren<SpriteRenderer>(true);
            if (playerSprite == null || render == null) return;
            render.sharedMaterial = playerSprite.sharedMaterial;
            render.sortingLayerID = playerSprite.sortingLayerID;
            render.sortingOrder = playerSprite.sortingOrder;
            styled = true;
        }

        private void Update()
        {
            if (render == null || !Bind()) return;
            if (flow.CurrentScreen != PresentationScreen.Gameplay || Time.time < quietUntil)
            {
                Halt();
                return;
            }

            Vector2 me = (Vector2)transform.position + Vector2.up * 0.2f;
            Vector2 playerRoot = vision.transform.position;
            Vector2 target = playerRoot + Vector2.up * 0.25f;
            float distance = Vector2.Distance(me, target);
            moving = false;

            switch (kind)
            {
                case SecondaryEnemyKind.Limpiador: RunGround(me, target, distance, 5f, 2.6f, 1.1f); break;
                case SecondaryEnemyKind.Dron: RunDrone(me, target, distance); break;
                case SecondaryEnemyKind.Altavoz: RunSpeaker(me, target, distance); break;
                default: RunProfessor(me, target, distance, playerRoot); break;
            }

            Animate();
        }

        private void RunGround(Vector2 me, Vector2 target, float distance, float sense, float chaseSpeed, float patrolSpeed)
        {
            bool sees = distance <= sense && Clear(me, target);
            if (sees)
            {
                if (state != State.Chase) OnSpotted();
                state = State.Chase;
                lastSeen = target;
                lastSeenTime = Time.time;
            }

            if (state == State.Chase)
            {
                MoveToward(target, chaseSpeed);
                if (!sees && Time.time - lastSeenTime > 2f) { state = State.Search; searchUntil = Time.time + 2f; }
                if (distance < 0.5f) Catch("El limpiador del campus te arrolló.");
            }
            else if (state == State.Search)
            {
                MoveToward(lastSeen, chaseSpeed * 0.6f);
                if (Vector2.Distance(me, lastSeen) < 0.3f || Time.time > searchUntil) state = State.Patrol;
            }
            else
            {
                Vector2 point = home + new Vector2(waypoint == 0 ? 3f : -3f, 0f);
                MoveToward(point, patrolSpeed);
                if (Vector2.Distance(transform.position, point) < 0.3f) waypoint = 1 - waypoint;
            }
        }

        private void RunDrone(Vector2 me, Vector2 target, float distance)
        {
            bool sees = distance <= 4.5f && Clear(me, target);
            if (sees)
            {
                if (state != State.Chase) OnSpotted();
                state = State.Chase;
                lastSeen = target;
                lastSeenTime = Time.time;
            }

            if (state == State.Chase)
            {
                MoveToward(target, 2.8f);
                if (!sees && Time.time - lastSeenTime > 2.5f) { state = State.Search; searchUntil = Time.time + 2f; }
                if (distance < 0.5f) Catch("El dron vigía te localizó.");
            }
            else if (state == State.Search)
            {
                MoveToward(lastSeen, 1.8f);
                if (Vector2.Distance(me, lastSeen) < 0.3f || Time.time > searchUntil) state = State.Patrol;
            }
            else
            {
                angle += Time.deltaTime * 0.6f;
                Vector2 orbit = home + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 2.5f;
                MoveToward(orbit, 1.4f);
            }
        }

        private void RunSpeaker(Vector2 me, Vector2 target, float distance)
        {
            bool inside = distance <= 5f && Clear(me, target);
            exposure = inside ? exposure + Time.deltaTime : Mathf.Max(0f, exposure - Time.deltaTime * 2f);
            moving = exposure > 0.2f; // anima las ondas mientras te "escucha"
            if (exposure > 2.5f && Time.time > nextScream)
            {
                nextScream = Time.time + 12f;
                session.ShowMessage("ECO: \u00ab\u00bfEst\u00e1s ah\u00ed?\u00bb");
                EscapeUNIFRANZ.Narrative.ProjectAudioHooks.EmitAt(EscapeUNIFRANZ.Narrative.AudioCue.RobotChase, transform.position);
                for (int i = 0; i < All.Count; i++) if (All[i] != this) All[i].Alert(target, 6f);
            }
        }

        private void RunProfessor(Vector2 me, Vector2 target, float distance, Vector2 playerRoot)
        {
            bool lit = false;
            if (vision.FlashlightActive && visual != null)
            {
                Vector2 aim = PlayerFlashlightVisual.ResolveAimVector(visual.CurrentDirection);
                lit = DetectionSensor2D.IsInField(playerRoot, me, aim, 6f, 70f) && Clear(target, me);
            }

            bool aware = distance <= 10f && (distance <= 5f || Clear(me, target));
            if (aware && !lit)
            {
                MoveToward(target, 1.9f);
                if (distance < 0.5f) Catch("El profesor estático te alcanzó en la oscuridad.");
            }
            else
            {
                Halt();
            }
        }

        private void OnSpotted()
        {
            EscapeUNIFRANZ.Narrative.ProjectAudioHooks.EmitAt(EscapeUNIFRANZ.Narrative.AudioCue.RobotChase, transform.position);
            if (Time.time >= nextAlertMessage)
            {
                nextAlertMessage = Time.time + 15f;
                session.ShowMessage(kind == SecondaryEnemyKind.Dron ? "DRON: SUJETO DETECTADO." : "LIMPIEZA: OBSTÁCULO DETECTADO.");
            }
        }

        private void Catch(string reason)
        {
            DefeatJumpScareKey.Set(FaceKey(kind));
            if (session.RequestDefeat(null, reason)) quietUntil = Time.time + 6f;
            else DefeatJumpScareKey.Set(null);
            Halt();
        }

        private void MoveToward(Vector2 point, float speed)
        {
            Vector2 delta = point - (Vector2)transform.position;
            if (delta.sqrMagnitude < 0.0004f) { Halt(); return; }
            Vector2 direction = delta.normalized;
            moving = true;
            if (Mathf.Abs(direction.x) > 0.05f) render.flipX = direction.x < 0f;
            if (body != null) body.linearVelocity = direction * speed;
            else transform.position += (Vector3)(direction * speed * Time.deltaTime);
        }

        private void Halt()
        {
            if (body != null) body.linearVelocity = Vector2.zero;
        }

        private void Animate()
        {
            if (frames == null || frames.Length < 2) return;
            animTime += Time.deltaTime;
            int index = moving ? (int)(animTime / 0.25f) % 2 : 0;
            render.sprite = frames[index];
        }

        private bool Clear(Vector2 from, Vector2 to)
        {
            RaycastHit2D[] hits = Physics2D.LinecastAll(from, to);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D c = hits[i].collider;
                if (c == null || c.isTrigger || c.transform.IsChildOf(transform)) continue;
                if (c.GetComponentInParent<PlayerVisionController>() != null) continue;
                if (c.attachedRigidbody != null && c.attachedRigidbody.bodyType != RigidbodyType2D.Static) continue;
                return false;
            }

            return true;
        }
    }

    /// <summary>Puente mínimo para asignar la cara del próximo jump scare.</summary>
    public static class DefeatJumpScareKey
    {
        public static void Set(string key) { EscapeUNIFRANZ.UI.DefeatJumpScare.NextFace = key; }
    }
}
