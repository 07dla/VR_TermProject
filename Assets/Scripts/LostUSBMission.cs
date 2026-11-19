using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public sealed class LostUSBMission : MonoBehaviour
{
    [SerializeField] private float duration = 60f;
    [SerializeField] private Animator professorAnimator;
    private Camera playerCamera;
    private float remaining;
    private int score = 100;
    private int searchedCount;
    private int revealedCount;
    private SearchSpot[] spots;
    private bool complete;
    private bool introduced;
    private bool active;
    private bool carryingAuthentic;
    private Transform professorPoint;
    private void Start()
    {
        if (GameProgress.OckComplete)
        {
            complete = true;
            MissionHUD.Instance?.ShowAlreadyCompleted("옥수열 교수님의 USB 수색 미션", GameProgress.OckScore);
            return;
        }

        playerCamera = Camera.main; remaining = duration;
        GameObject professor=GameObject.Find("옥수열 교수님 · 데이터 보관실 캐릭터"); professorPoint=professor!=null?professor.transform:null;
        spots = FindObjectsByType<SearchSpot>(FindObjectsSortMode.None);
        ShuffleUsbLocations();
        MissionHUD.Instance?.SetTitle("03  /  국제 학회 발표 · USB 수색");
        MissionHUD.Instance?.SetObjective("슬픔에 빠진 교수님에게 다가가 E를 눌러 말을 거세요.");
        MissionHUD.Instance?.SetTimer(remaining, duration);
        MissionHUD.Instance?.SetAffinity(0);
        OpenBriefing();
    }

    private void ShuffleUsbLocations()
    {
        var populatedSpots = new List<SearchSpot>();
        var candidates = new List<SearchableUSB>();
        var slots = new List<Vector3>();
        foreach (SearchSpot spot in spots)
        {
            if (spot == null || spot.contents == null || spot.contents.Length == 0 || spot.contents[0] == null) continue;
            SearchableUSB item = spot.contents[0];
            populatedSpots.Add(spot);
            candidates.Add(item);
            slots.Add(item.transform.position);
        }

        if (candidates.Count < 2) return;
        for (int i = candidates.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            SearchableUSB swap = candidates[i];
            candidates[i] = candidates[j];
            candidates[j] = swap;
        }

        SearchableUSB authentic = null;
        foreach (SearchableUSB item in candidates)
            if (item != null && item.description != null && item.description.Contains("동아대 황금")) { authentic = item; break; }

        for (int i = 0; i < candidates.Count; i++)
        {
            SearchableUSB item = candidates[i];
            item.transform.position = slots[i];
            item.isAuthentic = item == authentic;
            populatedSpots[i].contents = new[] { item };
        }
    }
    private void Update()
    {
        if (complete) return;
        if (!introduced)
        {
            bool near=playerCamera!=null && professorPoint!=null && Vector3.Distance(playerCamera.transform.position,professorPoint.position)<3.2f;
            MissionHUD.Instance?.SetInteractionPrompt(near?"[ E ] 옥수열 교수님께 말을 건다":"");
            if(near && Keyboard.current?.eKey.wasPressedThisFrame==true) OpenBriefing();
            return;
        }
        if (!active) return;
        remaining -= Time.deltaTime; MissionHUD.Instance?.SetTimer(remaining, duration);
        if (remaining <= 0) { Finish(false); return; }
        if (carryingAuthentic)
        {
            bool nearProfessor = professorPoint != null && Vector3.Distance(playerCamera.transform.position, professorPoint.position) < 3.2f;
            MissionHUD.Instance?.SetInteractionPrompt(nearProfessor ? "[ E ] 황금 USB를 옥수열 교수님께 전달" : "황금 USB를 교수님께 가져가세요.");
            if (nearProfessor && Keyboard.current?.eKey.wasPressedThisFrame == true)
            {
                if (professorAnimator != null) professorAnimator.SetTrigger("OnSuccess");
                MissionHUD.Instance?.SetAffinity(Mathf.Max(85, score));
                MissionHUD.Instance?.Feedback("찾았군! 자네는 우리 과의 구원자야!", true);
                Finish(true);
            }
            return;
        }
        if (playerCamera == null) return;
        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f));
        if (!Physics.Raycast(ray, out RaycastHit hit, 7f))
        {
            MissionHUD.Instance?.SetInteractionPrompt("수색 지점을 조준하고 [ Q ]를 누르세요.");
            return;
        }
        SearchSpot spot = hit.collider.GetComponentInParent<SearchSpot>();
        SearchableUSB usb = hit.collider.GetComponentInParent<SearchableUSB>();
        bool canSearch = spot != null || usb != null;
        MissionHUD.Instance?.SetInteractionPrompt(canSearch ? "[ Q ] " + (spot != null ? spot.locationName + " 열어 조사" : "USB 확인") : "수색 지점을 조준하고 [ Q ]를 누르세요.");
        if (!canSearch || Keyboard.current?.qKey.wasPressedThisFrame != true) return;
        if (spot != null)
        {
            SearchLocation(spot);
            return;
        }
        if (usb.isAuthentic)
        {
            carryingAuthentic = true;
            usb.gameObject.SetActive(false);
            MissionHUD.Instance?.Feedback("황금 USB 발견! 옥수열 교수님께 전해주세요.", true);
            MissionHUD.Instance?.SetObjective("황금 USB 확보 · 교수님에게 가져가 E를 눌러 전달하세요.");
        }
        else
        {
            score = Mathf.Max(0, score - 16);
            MissionHUD.Instance?.SetAffinity(score);
            remaining = Mathf.Max(0, remaining - 4f);
            MissionHUD.Instance?.Feedback(usb.description + " · 가짜 USB! 4초를 잃었습니다.", false);
            usb.gameObject.SetActive(false);
            RefreshObjective("다른 수색 지점과 후보를 살펴보세요.");
        }
    }

    private void OpenBriefing()
    {
        introduced=true;
        MissionHUD.Instance?.ShowQuestBriefing("옥수열 교수님의 긴급 의뢰", "자네! 내가 1시간 뒤 국제 학회 발표인데.. USB가 보이지 않는다네.. 혹시 찾아주겠나?", "연구실을 수색해 동아대 로고가 새겨진 황금 USB를 찾아 전달하세요.",
            "• 서랍·책장·논문 더미·보관 상자를 조준하고 Q로 열기\n• USB 후보가 나타나면 조준하고 Q로 확인\n• 가짜 USB는 시간과 호감도를 깎습니다\n• 제한 시간 60초 · 의자 밑은 빈 함정일 수 있습니다", "난이도  ★★★☆☆", "♡ 0 / 100", BeginQuest);
    }

    private void BeginQuest() { active=true; remaining=duration; MissionHUD.Instance?.SetObjective("수색 지점을 조준하고 Q를 누르세요. 진짜 USB 위치는 매번 달라집니다."); MissionHUD.Instance?.Feedback("의뢰 수락 · 남은 시간 60초",true); }

    private void SearchLocation(SearchSpot spot)
    {
        int found = spot.Search();
        if (found < 0)
        {
            MissionHUD.Instance?.Feedback("이미 확인한 곳입니다. " + spot.clue, false);
            return;
        }

        searchedCount++;
        revealedCount += found;
        remaining = Mathf.Max(0, remaining - 1.25f);
        if (found == 0)
        {
            score = Mathf.Max(0, score - 5);
            MissionHUD.Instance?.SetAffinity(score);
            MissionHUD.Instance?.Feedback(spot.clue + " · 이곳에는 USB가 없습니다.", false);
        }
        else
        {
            score=Mathf.Min(100,score+3); MissionHUD.Instance?.SetAffinity(score);
            MissionHUD.Instance?.Feedback(spot.locationName + " 조사 완료 · USB 후보 " + found + "개 발견", true);
        }
        RefreshObjective("발견한 USB 후보를 하나씩 확인하세요.");
    }

    private void RefreshObjective(string hint)
    {
        MissionHUD.Instance?.SetObjective("수색 지점 " + searchedCount + "/" + spots.Length + "  ·  후보 " + revealedCount + "개  ·  " + hint);
    }
    private void Finish(bool success)
    {
        complete = true;
        MissionHUD.Instance?.SetInteractionPrompt(string.Empty);
        GameProgress.Complete("Ock", score);
        if (!success) MissionHUD.Instance?.ShowTimeOver();
        MissionHUD.Instance?.SetObjective(success ? string.Empty : "시간 종료 · 점수를 기록했습니다. 복도로 돌아가세요.");
        if (success) MissionHUD.Instance?.ShowMissionClear(score);
        else MissionHUD.Instance?.Feedback("시간이 다 됐습니다.", false);
    }
}
