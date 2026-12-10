using System.Collections.Generic;

namespace Game.Data
{
    /// <summary>게임 데이터가 서로 맞는지 본다. 파일만 고쳐서 내용을 늘릴 때 틀린 곳을 알려 준다.</summary>
    public static class GameDataCheck
    {
        /// <summary>틀린 곳을 글자로 돌려준다. 비어 있으면 문제가 없다.</summary>
        public static List<string> Problems(GameData data)
        {
            var problems = new List<string>();
            if (data == null)
            {
                problems.Add("데이터가 없다.");
                return problems;
            }

            if (data.quota <= 0) problems.Add("할당량(quota)이 0 이하다.");

            WorkHoursData[] workHours = Lists.Of(data.workHours);
            if (workHours.Length == 0) problems.Add("근무 시간 선택지(workHours)가 없다.");
            for (int i = 0; i < workHours.Length; i++)
            {
                if (workHours[i] == null || string.IsNullOrEmpty(workHours[i].name))
                {
                    problems.Add("근무 시간 선택지의 " + (i + 1) + "번째에 이름이 없다.");
                }
                else if (!(workHours[i].minutesPerSecond > 0f))
                {
                    problems.Add("근무 시간 선택지 " + workHours[i].name + "의 1초당 분(minutesPerSecond)이 0 이하다.");
                }
            }

            var seats = new HashSet<string>();
            if (string.IsNullOrEmpty(data.playerName)) problems.Add("플레이어 자리 번호(playerName)가 없다.");
            else seats.Add(data.playerName);

            CoworkerData[] coworkers = Lists.Of(data.coworkers);
            for (int i = 0; i < coworkers.Length; i++)
            {
                if (coworkers[i] == null || string.IsNullOrEmpty(coworkers[i].name))
                {
                    problems.Add("동료의 " + (i + 1) + "번째에 자리 번호(name)가 없다.");
                }
                else if (!seats.Add(coworkers[i].name))
                {
                    problems.Add("자리 번호가 겹친다: " + coworkers[i].name);
                }
                else if (coworkers[i].amount < 0)
                {
                    problems.Add("동료 " + coworkers[i].name + "의 시작 금액이 음수다.");
                }
            }

            var schemes = new HashSet<string>();
            foreach (ScriptData script in Lists.Of(data.scripts))
            {
                if (script == null || string.IsNullOrEmpty(script.id)) problems.Add("식별자가 없는 대본이 있다.");
                else if (!schemes.Add(script.id)) problems.Add("대본 식별자가 겹친다: " + script.id);
            }

            var personaIds = new HashSet<string>();
            foreach (PersonaData persona in Lists.Of(data.personas))
            {
                if (persona == null || string.IsNullOrEmpty(persona.id))
                {
                    problems.Add("식별자가 없는 인물이 있다.");
                    continue;
                }
                if (!personaIds.Add(persona.id)) problems.Add("인물 식별자가 겹친다: " + persona.id);
                if (!schemes.Contains(persona.scheme ?? "")) problems.Add("인물 " + persona.id + "의 수법에 맞는 대본이 없다: " + persona.scheme);
                if (persona.trust < 0 || persona.trust > 100) problems.Add("인물 " + persona.id + "의 시작 신뢰도가 0~100을 벗어났다.");
                if (persona.mood < 0 || persona.mood > 100) problems.Add("인물 " + persona.id + "의 시작 기분이 0~100을 벗어났다.");
                if (persona.amount < 0) problems.Add("인물 " + persona.id + "의 금액이 음수다.");
                if (!persona.lead && persona.day < 1) problems.Add("인물 " + persona.id + "의 열리는 날이 없다.");

                var clueIds = new HashSet<string>();
                foreach (ClueData clue in Lists.Of(persona.clues))
                {
                    if (clue == null || string.IsNullOrEmpty(clue.id)) problems.Add("인물 " + persona.id + "에 식별자가 없는 단서가 있다.");
                    else clueIds.Add(clue.id);
                }
                foreach (PostData post in Lists.Of(persona.posts))
                {
                    if (post != null && !string.IsNullOrEmpty(post.clue) && !clueIds.Contains(post.clue))
                    {
                        problems.Add("인물 " + persona.id + "의 게시글이 없는 단서를 가리킨다: " + post.clue);
                    }
                }
            }

            DayData[] days = Lists.Of(data.days);
            for (int i = 0; i < days.Length; i++)
            {
                if (days[i] == null || days[i].day != i + 1) problems.Add("날짜 데이터의 " + (i + 1) + "번째가 " + (i + 1) + "일차가 아니다.");
                else if (days[i].quota <= 0) problems.Add((i + 1) + "일차 할당량이 0 이하다.");
            }

            var lineKeys = new HashSet<string>();
            foreach (LineSetData set in Lists.Of(data.bossLines))
            {
                if (set == null || string.IsNullOrEmpty(set.key)) problems.Add("이름표가 없는 실장님 문장 묶음이 있다.");
                else if (!lineKeys.Add(set.key)) problems.Add("실장님 문장 묶음의 이름표가 겹친다: " + set.key);
            }

            return problems;
        }
    }
}
