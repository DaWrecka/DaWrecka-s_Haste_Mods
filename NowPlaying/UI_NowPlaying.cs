using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;

namespace NowPlaying
{
	public class UI_NowPlaying : MonoBehaviour
	{
		private static string currentTrack, currentArtist;
		private static string pendingTrack, pendingArtist;
		private float activeFadeTimer;
		private TextMeshProUGUI text;

		private static UI_NowPlaying _instance;
		private static GameObject staticGameObject;
		private static bool _bDisposed = false;
		private const float FRAMEINTERVAL = 30f;
		private static float frameTimer = 30f;
		public static UI_NowPlaying instance
		{
			get
			{
				if (_instance == null)
				{
					InitialiseUI();
				}
				return _instance;
			}
		}
		private static float fadeTime = 5f; // Time for the track name and title to remain on screen.

		public static void InitialiseUI()
		{
			_instance = UnityEngine.Object.FindFirstObjectByType<UI_NowPlaying>();
			//_instance = UnityEngine.Object.FindObjectOfType<UI_NowPlaying>();
			if (_instance == null)
			{
				var leftCorner = GameObject.Find("GAME/UI_Gameplay/LeftCorner/Scale/Speed");
				if (leftCorner == null)
					return;

				var rightCorner = GameObject.Find("GAME/UI_Gameplay/RightCorner/Scale");
				//var distanceElement = GameObject.Find("GAME/UI_Gameplay/LeftCorner/Scale/Distance");
				staticGameObject = GameObject.Instantiate(leftCorner);
				staticGameObject.name = "LeftCornerCopy";
				staticGameObject.transform.SetParent(rightCorner.transform, false);
				staticGameObject.GetComponent<RectTransform>().anchoredPosition = new Vector2(-100f, -900f);
				//leftCopy.transform.SetLocal(new Vector2(0f, -900f), new Quaternion(0f, 0f, 0f, 0f));
				GameObject.Destroy(staticGameObject.GetComponent<UI_Speed>());
				_instance = staticGameObject.AddComponent<UI_NowPlaying>();
				DontDestroyOnLoad(staticGameObject);
			}
		}

		public static void SetFadeTime(float time)
		{
			fadeTime = time;
		}

		public IEnumerator Start()
		{
			Debug.Log($"UI_NowPlaying initialising");
			if (_instance == null)
			{
				InitialiseUI();
			}
			else if (_instance != this)
			{
				Destroy(gameObject);
				yield break;
			}

			yield return new WaitUntil(() => gameObject != null);

			Debug.Log("GameObject initialised");
			text = gameObject.GetComponent<TextMeshProUGUI>();
			text.text = "";
			if (fadeTime > 0)
			{
				gameObject.SetActive(false);
			}
			Debug.Log($"UI_NowPlaying initialised.");
		}

		private void OnDestroy()
		{
			_bDisposed = true;
		}

		public void NotifyNewTrack(string title, string artist)
		{
			if (_instance == null)
			{
				Debug.LogError("NotifyNewTrack with no GameObject!");
				pendingTrack = title;
				pendingArtist = artist;
				return;
			}

			if (fadeTime > 0)
			{
				activeFadeTimer = fadeTime;
				gameObject.SetActive(true);
				
			}
			currentTrack = title;
			currentArtist = artist;
			text.text = $"<size=18>Now Playing</size>\n<size=24>{artist}\n{title}</size>";
		}

		public void Update()
		{
			if (_instance == null)
			{
				return;
			}

			if (!String.IsNullOrEmpty(pendingTrack))
			{
				if (--frameTimer < 0)
				{
					frameTimer = FRAMEINTERVAL;
					NotifyNewTrack(pendingTrack, pendingArtist);
					pendingTrack = "";
					pendingArtist = "";
				}
			}

			activeFadeTimer -= Time.deltaTime;
			if (activeFadeTimer > 0)
				return;

			gameObject.SetActive(false);
		}
	}
}
