using System;
using System.Net.Http;
using System.Threading.Tasks;
using System.IO;
using System.Diagnostics;

namespace Utils.ExtensionMethods
{
	class MyBadRequestExeption : Exception
	{
		public MyBadRequestExeption(string message)
			:base(message)
		{

		}
	}

	/// <summary>
	///		Class containing HttpClient extensions which can repeat the calls.
	/// </summary>
	public static class HttpClientExtensions
	{
		private static object lockObject = new object();
		/// <summary>
		///		Default settings for exception handling in GET requests.
		///		Default settings is to ignore MyBadRequestExeption. (after catching this is rehrown)
		///		and repeat request in increasing intervals in the case of other failures
		/// </summary>
		private static ExceptionHandler getRepeater = new ExceptionRepeater<MyBadRequestExeption>("GET failed");
		/// <summary>
		///		Default settings for exception handling in POST requests.
		///		Default settings is to ignore MyBadRequestExeption. (after catching this is rehrown)
		///		and repeat request in increasing intervals in the case of other failures
		/// </summary>
		private static ExceptionHandler postRepeater = new ExceptionRepeater<MyBadRequestExeption>("POST failed");
		/// <summary>
		///		Sends GET requests. It handles exceptions accorging to settings in getRepeater.
		/// </summary>
		/// <param name="client"></param>
		/// <param name="uri"></param>
		/// <returns></returns>
		public static HttpResponseMessage MyGet(this HttpClient client, string uri)
		=>
			Log.Global.Func("!!! GET", uri, () =>
				getRepeater.Try<Exception, HttpResponseMessage>(() =>
					Log.Global.Func("try GET", uri, () => {
						HttpResponseMessage response = client.GetAsync(uri).Result;
						if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
							throw new MyBadRequestExeption(response.Content.ReadAsStringAsync().Result);
						if (!response.IsSuccessStatusCode)
							throw new Exception($"Error {response.StatusCode}: {response.ReasonPhrase}/{response.Content}");
						return response;
					})
				)
			);

		/// <summary>
		///		Calls GET request and parses the answer using Newtnsoft to type T.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="client"></param>
		/// <param name="uri"></param>
		/// <returns></returns>
		public static T MyGetObject<T>(this HttpClient client, string uri)
		{
			return Newtonsoft.Json.JsonConvert.DeserializeObject<T>(client.MyGet(uri).Content.ReadAsStringAsync().Result);
		}

		/// <summary>
		///		Mehod for sending post request which allows to set a handler for handiling the exceptions.
		/// </summary>
		/// <param name="client"></param>
		/// <param name="uri"></param>
		/// <param name="stringContent"></param>
		/// <param name="exceptionHandler"></param>
		/// <returns></returns>
		public static HttpResponseMessage MyPost(this HttpClient client, string uri, StringContent stringContent, ExceptionHandler exceptionHandler = null)
		{
			var task = Task.Run(() => client.MyPostAsync(uri, stringContent, exceptionHandler).Result);
			task.Wait();
			return task.Result;
		}

		private static string makeShort(string postData)
		{
			if (postData.Length < 500) return postData;
			else return postData.Substring(0, 250) + $" ... showing only 500 of {postData.Length} characters ... " + postData.Substring(postData.Length - 250);
		}

		/// <summary>
		///		Assync method for sending PostRequests which allows to set exceptionHandler.
		/// </summary>
		/// <param name="client"></param>
		/// <param name="uri"></param>
		/// <param name="stringContent"></param>
		/// <param name="exceptionHandler"></param>
		/// <returns></returns>
		public static async Task<HttpResponseMessage> MyPostAsync(this HttpClient client, string uri, StringContent stringContent, ExceptionHandler exceptionHandler = null)
		{
			if (exceptionHandler == null) exceptionHandler = postRepeater;
			string content = stringContent.ReadAsStringAsync().Result;
			string shortContent = $"\"{makeShort(content).Replace("\"","")}\"";
			var headers = stringContent.Headers;
			string charset = headers.ContentType.CharSet;
			string mediaType = headers.ContentType.MediaType;

			return await Log.Global.FuncAsync("!!! POST", uri, () =>
				exceptionHandler.TryAsync<Exception, HttpResponseMessage>(() =>
					Log.Global.FuncAsync("try POST", uri + "::" + shortContent, async () => {
						lock (HttpClientExtensions.lockObject)
						{
							File.WriteAllText(Path.Combine(Utils.IO.Directory.LogsDir, "post.uri.txt"), uri);
							File.WriteAllText(Path.Combine(Utils.IO.Directory.LogsDir, "post.content.txt"), content);
						}
						var newContent = new StringContent(content, System.Text.Encoding.GetEncoding(charset), mediaType);
						HttpResponseMessage response = await client.PostAsync(uri, newContent).ConfigureAwait(false);
						if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
							throw new MyBadRequestExeption(response.Content.ReadAsStringAsync().Result);
						if (!response.IsSuccessStatusCode)
							throw new Exception($"Error {response.StatusCode}: {response.ReasonPhrase}/{response.Content.ReadAsStringAsync().Result}");
						return response;
					})
				)
			);//.ConfigureAwait(false);
		}

		/// <summary>
		///		Synchronous method for sending POST requests with string data allowing to set exception handler.
		/// </summary>
		/// <param name="client"></param>
		/// <param name="uri"></param>
		/// <param name="stringContent"></param>
		/// <param name="exceptionHandler"></param>
		/// <returns></returns>
		public static string MyPostSynchronous(this HttpClient client, string uri, StringContent stringContent, ExceptionHandler exceptionHandler = null)
		{
			if (exceptionHandler == null) exceptionHandler = postRepeater;
			string content = stringContent.ReadAsStringAsync().Result;
			string shortContent = $"\"{makeShort(content).Replace("\"", "")}\"";
			var headers = stringContent.Headers;
			string charset = headers.ContentType.CharSet;
			string mediaType = headers.ContentType.MediaType;

			return Log.Global.Func("!!! POST", uri, () =>
				exceptionHandler.Try<Exception, string>(() =>
					Log.Global.Func("try POST", uri + "::" + shortContent, () => {
						lock (HttpClientExtensions.lockObject)
						{
							File.WriteAllText(Path.Combine(Utils.IO.Directory.LogsDir, "post.uri.txt"), uri);
							File.WriteAllText(Path.Combine(Utils.IO.Directory.LogsDir, "post.content.txt"), content);
						}
						var newContent = new StringContent(content, System.Text.Encoding.GetEncoding(charset), mediaType);
						HttpResponseMessage response = client.PostAsync(uri, newContent).Result;
						if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
							throw new MyBadRequestExeption(response.Content.ReadAsStringAsync().Result);
						if (!response.IsSuccessStatusCode)
							throw new Exception($"Error {response.StatusCode}: {response.ReasonPhrase}/{response.Content.ReadAsStringAsync().Result}");
						return response.Content.ReadAsStringAsync().Result;
					})
				)
			);//.ConfigureAwait(false);
		}

		/// <summary>
		///		Synchronous method for sending POST requests with data to be serialized using json allowing to set exception handler.
		/// </summary>
		/// <param name="client"></param>
		/// <param name="uri"></param>
		/// <param name="stringContent"></param>
		/// <param name="exceptionHandler"></param>
		/// <returns></returns>
		public static string MyPostSynchronous<T>(this HttpClient client, string uri, T data, ExceptionHandler exceptionHandler = null)
		{
			return MyPostSynchronous(client, uri, Newtonsoft.Json.JsonConvert.SerializeObject(data), exceptionHandler);
		}
	}
}
