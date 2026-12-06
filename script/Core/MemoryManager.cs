using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using LacieEngine.API;

namespace LacieEngine.Core
{
	[Injectable]
	public class MemoryManager : Node, IMemoryManager, IModule
	{
		private Dictionary<string, Resource> systemCache;

		private Dictionary<string, Resource> userCache;

		private Queue<string> _loadQueue;

		public void Init()
		{
			if (!IsInsideTree())
			{
				Name = "CacheAgent";
				systemCache = new Dictionary<string, Resource>();
				userCache = new Dictionary<string, Resource>();
				_loadQueue = new Queue<string>();
				Game.Root.AddChild(this);
				SetProcess(true);
			}
		}

		public void Cache(string path)
		{
			if (!userCache.ContainsKey(path))
			{
				_loadQueue.Enqueue(path);
			}
		}

		public override void _Process(float delta)
		{
			DrainQueue(8);
		}

		public void SystemCache(string path)
		{
			if (!systemCache.ContainsKey(path))
			{
				systemCache[path] = ResourceLoader.Load(path);
			}
		}

		public void Clean()
		{
			userCache.Clear();
			ForceGC();
		}

		public async Task WaitForCompletion()
		{
			while (!_loadQueue.IsEmpty())
			{
				DrainQueue(8);
				await GDUtil.DelayOneFrame();
			}
		}

		private void ForceGC()
		{
			GC.Collect();
			GC.WaitForPendingFinalizers();
			GC.Collect();
		}

		private void DrainQueue(int max)
		{
			for (int i = 0; i < max && !_loadQueue.IsEmpty(); i++)
			{
				string path = _loadQueue.Dequeue();
				if (!userCache.ContainsKey(path))
				{
					userCache[path] = ResourceLoader.Load(path);
				}
			}
		}
	}
}
