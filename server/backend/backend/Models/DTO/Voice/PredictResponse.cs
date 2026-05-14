namespace backend.Models.DTO.Voice
{
	public sealed class PredictResponse
	{
		public string attr { get; }
		public string action { get; }
		public int valid { get; }
		public string result { get; }

		public PredictResponse(string attr, string action, int valid, string result)
		{
			this.attr = attr;
			this.action = action;
			this.valid = valid;
			this.result = result;
		}
	}
}